#include <openvr.h>
#include "pose_math.h"

#include <algorithm>
#include <array>
#include <chrono>
#include <cmath>
#include <cstring>
#include <cstdlib>
#include <iomanip>
#include <iostream>
#include <string>
#include <thread>
#include <utility>
#include <vector>

namespace {
constexpr char kDriverSection[] = "driver_handtracker_override_bridge";
constexpr char kSetupSection[] = "driver_handtracker_override_bridge_setup";
constexpr char kLeftPath[] = "/devices/handtracker_override_bridge/HTOB-LEFT-001";
constexpr char kRightPath[] = "/devices/handtracker_override_bridge/HTOB-RIGHT-001";
constexpr char kLeftTarget[] = "/user/hand/left";
constexpr char kRightTarget[] = "/user/hand/right";
constexpr char kManagedKey[] = "override_managed";
constexpr uint32_t kDeviceCount = vr::k_unMaxTrackedDeviceCount;
constexpr int kCalibrationSamples = 90;
constexpr auto kSampleInterval = std::chrono::milliseconds(16);
constexpr double kMaxPositionSpreadMeters = 0.04;
constexpr double kMaxRotationSpreadDegrees = 12.0;

struct Device {
  vr::TrackedDeviceIndex_t index;
  std::string serial;
  std::string model;
  std::string role;
  std::string currentHandOverride;
};
using PoseArray = std::array<vr::TrackedDevicePose_t, kDeviceCount>;

std::string ReadProperty(vr::IVRSystem* system, vr::TrackedDeviceIndex_t index,
                         vr::ETrackedDeviceProperty property) {
  std::array<char, 256> buffer{};
  vr::ETrackedPropertyError error = vr::TrackedProp_Success;
  system->GetStringTrackedDeviceProperty(index, property, buffer.data(),
                                         static_cast<uint32_t>(buffer.size()), &error);
  return error == vr::TrackedProp_Success ? std::string(buffer.data()) : std::string{};
}

bool GetString(vr::IVRSettings* settings, const char* section, const char* key,
               std::string& value) {
  std::array<char, 512> buffer{};
  vr::EVRSettingsError error = vr::VRSettingsError_None;
  settings->GetString(section, key, buffer.data(), static_cast<uint32_t>(buffer.size()), &error);
  if (error != vr::VRSettingsError_None) return false;
  value = buffer.data();
  return true;
}

float GetFloat(vr::IVRSettings* settings, const std::string& key, float fallback = 0.0f) {
  vr::EVRSettingsError error = vr::VRSettingsError_None;
  const float value = settings->GetFloat(kDriverSection, key.c_str(), &error);
  return error == vr::VRSettingsError_None ? value : fallback;
}

int32_t GetInt(vr::IVRSettings* settings, const std::string& key, int32_t fallback = 0) {
  vr::EVRSettingsError error = vr::VRSettingsError_None;
  const int32_t value = settings->GetInt32(kDriverSection, key.c_str(), &error);
  return error == vr::VRSettingsError_None ? value : fallback;
}

bool GetBool(vr::IVRSettings* settings, const char* section, const char* key,
             bool& value) {
  vr::EVRSettingsError error = vr::VRSettingsError_None;
  value = settings->GetBool(section, key, &error);
  return error == vr::VRSettingsError_None;
}

bool SetString(vr::IVRSettings* settings, const char* section, const char* key,
               const std::string& value) {
  vr::EVRSettingsError error = vr::VRSettingsError_None;
  settings->SetString(section, key, value.c_str(), &error);
  return error == vr::VRSettingsError_None;
}

bool SetFloat(vr::IVRSettings* settings, const std::string& key, float value) {
  vr::EVRSettingsError error = vr::VRSettingsError_None;
  settings->SetFloat(kDriverSection, key.c_str(), value, &error);
  return error == vr::VRSettingsError_None;
}

bool SetInt(vr::IVRSettings* settings, const std::string& key, int32_t value) {
  vr::EVRSettingsError error = vr::VRSettingsError_None;
  settings->SetInt32(kDriverSection, key.c_str(), value, &error);
  return error == vr::VRSettingsError_None;
}

bool SetBool(vr::IVRSettings* settings, const char* section, const char* key,
             bool value) {
  vr::EVRSettingsError error = vr::VRSettingsError_None;
  settings->SetBool(section, key, value, &error);
  return error == vr::VRSettingsError_None;
}

int32_t GetSettingsInt(vr::IVRSettings* settings, const char* section, const char* key, int32_t fallback = 0) {
  vr::EVRSettingsError error = vr::VRSettingsError_None;
  const int32_t value = settings->GetInt32(section, key, &error);
  return error == vr::VRSettingsError_None ? value : fallback;
}

bool SetSettingsInt(vr::IVRSettings* settings, const char* section, const char* key, int32_t value) {
  vr::EVRSettingsError error = vr::VRSettingsError_None;
  settings->SetInt32(section, key, value, &error);
  return error == vr::VRSettingsError_None;
}

bool RemoveKey(vr::IVRSettings* settings, const char* section, const char* key) {
  vr::EVRSettingsError error = vr::VRSettingsError_None;
  settings->RemoveKeyInSection(section, key, &error);
  return error == vr::VRSettingsError_None;
}

int FindDeviceIndex(vr::IVRSystem* system, const std::string& serial,
                    vr::ETrackedDeviceClass expectedClass) {
  if (serial.empty()) return -1;
  for (vr::TrackedDeviceIndex_t i = 0; i < kDeviceCount; ++i) {
    if (!system->IsTrackedDeviceConnected(i) || system->GetTrackedDeviceClass(i) != expectedClass) continue;
    if (ReadProperty(system, i, vr::Prop_SerialNumber_String) == serial) return static_cast<int>(i);
  }
  return -1;
}

std::vector<Device> Enumerate(vr::IVRSystem* system, vr::IVRSettings* settings,
                              vr::ETrackedDeviceClass wantedClass) {
  std::vector<Device> result;
  for (vr::TrackedDeviceIndex_t i = 0; i < kDeviceCount; ++i) {
    if (!system->IsTrackedDeviceConnected(i) || system->GetTrackedDeviceClass(i) != wantedClass) continue;
    auto serial = ReadProperty(system, i, vr::Prop_SerialNumber_String);
    if (serial.empty() || serial.rfind("HTOB-", 0) == 0) continue;
    auto model = ReadProperty(system, i, vr::Prop_ModelNumber_String);
    std::string role;
    std::string mappedHand;
    if (wantedClass == vr::TrackedDeviceClass_Controller) {
      const auto handRole = system->GetControllerRoleForTrackedDeviceIndex(i);
      if (handRole == vr::TrackedControllerRole_LeftHand) role = "left role";
      else if (handRole == vr::TrackedControllerRole_RightHand) role = "right role";
    } else {
      const auto path = std::string("/devices/lighthouse/") + serial;
      GetString(settings, "TrackingOverrides", path.c_str(), mappedHand);
    }
    result.push_back({i, std::move(serial), std::move(model), std::move(role), std::move(mappedHand)});
  }
  return result;
}

int Choose(const std::vector<Device>& devices, const char* deviceType, const char* side) {
  std::cout << "\nSelect the " << deviceType << " for the " << side << " hand:\n";
  for (size_t i = 0; i < devices.size(); ++i) {
    std::cout << "  " << (i + 1) << ") " << devices[i].model
              << "  [serial: " << devices[i].serial << "]";
    if (!devices[i].role.empty()) std::cout << "  [" << devices[i].role << "]";
    if (!devices[i].currentHandOverride.empty())
      std::cout << "  [current SteamVR mapping: " << devices[i].currentHandOverride << "]";
    std::cout << "\n";
  }
  std::cout << "  0) Leave unassigned\n> ";
  size_t choice = 0;
  if (!(std::cin >> choice) || choice > devices.size()) return -2;
  return choice == 0 ? -1 : static_cast<int>(choice - 1);
}

std::string SourceKey(const char* side, const char* kind) {
  return std::string(side) + "_" + kind + "_serial";
}

bool ConfigureSources(vr::IVRSystem* system, vr::IVRSettings* settings) {
  const auto trackers = Enumerate(system, settings, vr::TrackedDeviceClass_GenericTracker);
  const auto controllers = Enumerate(system, settings, vr::TrackedDeviceClass_Controller);
  if (trackers.empty() || controllers.empty()) {
    std::cerr << "Connect the Lighthouse trackers and physical controllers before source selection.\n";
    return false;
  }
  std::cout << "Choose the tracker and physical controller for each side. Existing SteamVR hand mappings are shown.\n";
  const int leftTracker = Choose(trackers, "Lighthouse tracker", "left");
  const int rightTracker = Choose(trackers, "Lighthouse tracker", "right");
  const int leftController = Choose(controllers, "physical controller", "left");
  const int rightController = Choose(controllers, "physical controller", "right");
  if (leftTracker < -1 || rightTracker < -1 || leftController < -1 || rightController < -1 ||
      (leftTracker >= 0 && rightTracker >= 0 && leftTracker == rightTracker) ||
      (leftController >= 0 && rightController >= 0 && leftController == rightController)) {
    std::cerr << "Selection invalid. Choose distinct devices for left and right.\n";
    return false;
  }
  bool ok = true;
  ok = SetString(settings, kDriverSection, SourceKey("left", "source").c_str(),
                 leftTracker < 0 ? "" : trackers[leftTracker].serial) && ok;
  ok = SetString(settings, kDriverSection, SourceKey("right", "source").c_str(),
                 rightTracker < 0 ? "" : trackers[rightTracker].serial) && ok;
  ok = SetString(settings, kDriverSection, SourceKey("left", "controller").c_str(),
                 leftController < 0 ? "" : controllers[leftController].serial) && ok;
  ok = SetString(settings, kDriverSection, SourceKey("right", "controller").c_str(),
                 rightController < 0 ? "" : controllers[rightController].serial) && ok;
  if (!ok) std::cerr << "SteamVR could not save the selected devices.\n";
  else std::cout << "Device selections saved. Existing TrackingOverrides were not changed.\n";
  return ok;
}

bool GetLivePose(vr::IVRSystem* system, int index, htob::pose::Pose& pose) {
  if (index < 0 || index >= static_cast<int>(kDeviceCount)) return false;
  PoseArray poses{};
  system->GetDeviceToAbsoluteTrackingPose(vr::TrackingUniverseStanding, 0.0f,
                                           poses.data(), static_cast<uint32_t>(poses.size()));
  const auto& devicePose = poses[static_cast<size_t>(index)];
  if (!devicePose.bPoseIsValid || devicePose.eTrackingResult != vr::TrackingResult_Running_OK) return false;
  pose = htob::pose::FromMatrix(devicePose.mDeviceToAbsoluteTracking);
  return true;
}

bool ReadSelectedSerials(vr::IVRSettings* settings, const char* side,
                         std::string& tracker, std::string& controller) {
  const bool haveTracker = GetString(settings, kDriverSection, SourceKey(side, "source").c_str(), tracker);
  const bool haveController = GetString(settings, kDriverSection, SourceKey(side, "controller").c_str(), controller);
  if (!haveTracker || !haveController || tracker.empty() || controller.empty()) {
    std::cerr << "Select both the tracker and controller for the " << side << " hand first.\n";
    return false;
  }
  return true;
}

htob::pose::Pose ReadOffset(vr::IVRSettings* settings, const char* side) {
  const std::string prefix = std::string(side) + "_offset_";
  return {{GetFloat(settings, prefix + "x"), GetFloat(settings, prefix + "y"), GetFloat(settings, prefix + "z")},
          htob::pose::Normalize({GetFloat(settings, prefix + "qw", 1.0f),
                                 GetFloat(settings, prefix + "qx"),
                                 GetFloat(settings, prefix + "qy"),
                                 GetFloat(settings, prefix + "qz")})};
}

bool SaveOffset(vr::IVRSettings* settings, const char* side, const std::string& tracker,
                const std::string& controller, const htob::pose::Pose& offset,
                double positionSpread, double rotationSpreadDegrees) {
  const std::string prefix = std::string(side) + "_offset_";
  bool ok = true;
  ok = SetFloat(settings, prefix + "x", static_cast<float>(offset.position.x)) && ok;
  ok = SetFloat(settings, prefix + "y", static_cast<float>(offset.position.y)) && ok;
  ok = SetFloat(settings, prefix + "z", static_cast<float>(offset.position.z)) && ok;
  ok = SetFloat(settings, prefix + "qw", static_cast<float>(offset.rotation.w)) && ok;
  ok = SetFloat(settings, prefix + "qx", static_cast<float>(offset.rotation.x)) && ok;
  ok = SetFloat(settings, prefix + "qy", static_cast<float>(offset.rotation.y)) && ok;
  ok = SetFloat(settings, prefix + "qz", static_cast<float>(offset.rotation.z)) && ok;
  ok = SetString(settings, kDriverSection, (std::string(side) + "_calibration_source_serial").c_str(), tracker) && ok;
  ok = SetString(settings, kDriverSection, (std::string(side) + "_calibration_controller_serial").c_str(), controller) && ok;
  ok = SetFloat(settings, std::string(side) + "_calibration_position_spread_m", static_cast<float>(positionSpread)) && ok;
  ok = SetFloat(settings, std::string(side) + "_calibration_rotation_spread_deg", static_cast<float>(rotationSpreadDegrees)) && ok;
  ok = SetInt(settings, std::string(side) + "_calibration_version", 1) && ok;
  return ok;
}

bool SetManualAdjustment(vr::IVRSettings* settings, const char* side, char** values) {
  std::array<double, 7> parsed{};
  for (size_t i = 0; i < parsed.size(); ++i) {
    char* end = nullptr;
    parsed[i] = std::strtod(values[i], &end);
    if (end == values[i] || *end != '\0' || !std::isfinite(parsed[i])) {
      std::cerr << "Offset values must be finite numbers.\n";
      return false;
    }
  }
  const double rotationNorm = parsed[3]*parsed[3] + parsed[4]*parsed[4] + parsed[5]*parsed[5] + parsed[6]*parsed[6];
  if (rotationNorm < 1e-12) {
    std::cerr << "Rotation must not be a zero quaternion.\n";
    return false;
  }
  const auto rotation = htob::pose::Normalize({parsed[3], parsed[4], parsed[5], parsed[6]});
  const std::array<float, 7> normalized = {
      static_cast<float>(parsed[0]), static_cast<float>(parsed[1]), static_cast<float>(parsed[2]),
      static_cast<float>(rotation.w), static_cast<float>(rotation.x),
      static_cast<float>(rotation.y), static_cast<float>(rotation.z)};
  const std::array<const char*, 7> suffixes = {"x", "y", "z", "qw", "qx", "qy", "qz"};
  bool ok = true;
  for (size_t i = 0; i < suffixes.size(); ++i)
    ok = SetFloat(settings, std::string(side) + "_adjustment_" + suffixes[i], normalized[i]) && ok;
  if (!ok) std::cerr << "SteamVR could not save the additional adjustment.\n";
  else std::cout << "Additional adjustment saved for the " << side << " hand.\n";
  return ok;
}

class CalibrationOverridePause {
 public:
  CalibrationOverridePause(vr::IVRSettings* settings, const char* side, const std::string& trackerSerial)
      : settings_(settings) {
    const std::string target = std::string("/user/hand/") + side;
    const std::string trackerPath = std::string("/devices/lighthouse/") + trackerSerial;
    const std::string virtualPath = std::strcmp(side, "left") == 0 ? kLeftPath : kRightPath;
    for (const auto& path : {trackerPath, virtualPath}) {
      if (path.empty() || path == "/devices/lighthouse/") continue;
      std::string value;
      if (GetString(settings_, "TrackingOverrides", path.c_str(), value) && value == target)
        entries_.push_back({path, value});
    }
    if (entries_.empty()) { ready_ = true; return; }

    bool saved = SetSettingsInt(settings_, kSetupSection, "calibration_pause_count", static_cast<int32_t>(entries_.size()));
    for (size_t i = 0; i < entries_.size(); ++i) {
      const auto suffix = std::to_string(i);
      saved = SetString(settings_, kSetupSection, ("calibration_pause_path" + suffix).c_str(), entries_[i].first) && saved;
      saved = SetString(settings_, kSetupSection, ("calibration_pause_value" + suffix).c_str(), entries_[i].second) && saved;
    }
    saved = SetBool(settings_, kSetupSection, "calibration_pause_active", true) && saved;
    if (!saved) { std::cerr << "Could not save temporary override restore data; calibration cancelled.\n"; return; }
    for (const auto& entry : entries_) {
      if (!RemoveKey(settings_, "TrackingOverrides", entry.first.c_str())) {
        std::cerr << "Could not pause the existing hand override; restoring it.\n";
        RestorePending(settings_);
        return;
      }
    }
    active_ = true;
    ready_ = true;
    std::cout << "Temporarily paused this hand's source override so SteamVR can expose the controller pose. It will be restored after calibration.\n";
    std::this_thread::sleep_for(std::chrono::milliseconds(300));
  }

  ~CalibrationOverridePause() { if (active_) Restore(); }
  bool Ready() const { return ready_; }

  bool Restore() {
    if (!active_) return ready_;
    const bool ok = RestorePending(settings_);
    active_ = false;
    if (ok) std::this_thread::sleep_for(std::chrono::milliseconds(200));
    return ok;
  }

  static bool RestorePending(vr::IVRSettings* settings) {
    bool active = false;
    GetBool(settings, kSetupSection, "calibration_pause_active", active);
    if (!active) return true;
    const int count = std::clamp(GetSettingsInt(settings, kSetupSection, "calibration_pause_count"), 0, 8);
    bool ok = true;
    for (int i = 0; i < count; ++i) {
      const auto suffix = std::to_string(i);
      std::string path, value, current;
      if (!GetString(settings, kSetupSection, ("calibration_pause_path" + suffix).c_str(), path) ||
          !GetString(settings, kSetupSection, ("calibration_pause_value" + suffix).c_str(), value)) {
        ok = false; continue;
      }
      if (GetString(settings, "TrackingOverrides", path.c_str(), current)) {
        if (current != value) std::cout << "An override changed during calibration; preserving " << path << ".\n";
        continue;
      }
      ok = SetString(settings, "TrackingOverrides", path.c_str(), value) && ok;
    }
    if (ok) {
      if (!SetBool(settings, kSetupSection, "calibration_pause_active", false)) return false;
      RemoveKey(settings, kSetupSection, "calibration_pause_count");
      for (int i = 0; i < count; ++i) {
        const auto suffix = std::to_string(i);
        RemoveKey(settings, kSetupSection, ("calibration_pause_path" + suffix).c_str());
        RemoveKey(settings, kSetupSection, ("calibration_pause_value" + suffix).c_str());
      }
      std::cout << "Previous hand overrides restored.\n";
    }
    return ok;
  }

 private:
  vr::IVRSettings* settings_;
  std::vector<std::pair<std::string, std::string>> entries_;
  bool ready_ = false;
  bool active_ = false;
};
bool Calibrate(vr::IVRSystem* system, vr::IVRSettings* settings, const char* side) {
  std::string trackerSerial, controllerSerial;
  if (!ReadSelectedSerials(settings, side, trackerSerial, controllerSerial)) return false;
  const int trackerIndex = FindDeviceIndex(system, trackerSerial, vr::TrackedDeviceClass_GenericTracker);
  const int controllerIndex = FindDeviceIndex(system, controllerSerial, vr::TrackedDeviceClass_Controller);
  if (trackerIndex < 0 || controllerIndex < 0) {
    std::cerr << "Selected tracker or controller is disconnected.\n";
    return false;
  }

  const auto previous = ReadOffset(settings, side);
  CalibrationOverridePause overridePause(settings, side, trackerSerial);
  if (!overridePause.Ready()) return false;
  std::cout << "Calibration reference: physical controller " << controllerSerial
            << "; source tracker " << trackerSerial << ".\n";
  const auto handoffDeadline = std::chrono::steady_clock::now() + std::chrono::seconds(3);
  int stablePhysicalFrames = 0;
  while (std::chrono::steady_clock::now() < handoffDeadline && stablePhysicalFrames < 5) {
    PoseArray poses{};
    system->GetDeviceToAbsoluteTrackingPose(vr::TrackingUniverseStanding, 0.0f,
                                             poses.data(), static_cast<uint32_t>(poses.size()));
    const auto& trackerPose = poses[static_cast<size_t>(trackerIndex)];
    const auto& controllerPose = poses[static_cast<size_t>(controllerIndex)];
    if (trackerPose.bPoseIsValid && controllerPose.bPoseIsValid &&
        trackerPose.eTrackingResult == vr::TrackingResult_Running_OK &&
        controllerPose.eTrackingResult == vr::TrackingResult_Running_OK) {
      const auto t = htob::pose::FromMatrix(trackerPose.mDeviceToAbsoluteTracking);
      const auto c = htob::pose::FromMatrix(controllerPose.mDeviceToAbsoluteTracking);
      const auto measuredOffset = htob::pose::Relative(t, c);
      const bool differsFromPrevious =
          htob::pose::Length(htob::pose::Sub(measuredOffset.position, previous.position)) >= 0.01 ||
          htob::pose::AngularDistanceRadians(measuredOffset.rotation, previous.rotation) >= 0.035;
      stablePhysicalFrames = differsFromPrevious ? stablePhysicalFrames + 1 : 0;
    } else {
      stablePhysicalFrames = 0;
    }
    if (stablePhysicalFrames < 5) std::this_thread::sleep_for(std::chrono::milliseconds(50));
  }
  if (stablePhysicalFrames < 5) {
    std::cerr << "Calibration cancelled: after pausing this hand's TrackingOverride, the controller-to-tracker pose still matched the previous calibration. SteamVR may still be returning the overridden controller pose, or the physical alignment has not changed enough to verify the handoff. No settings were changed.\n";
    return false;
  }
  std::cout << "Physical controller pose confirmed after override handoff.\n";
  std::cout << "Hold the controller naturally and keep the hand relaxed. Capturing "
            << kCalibrationSamples << " pose samples; please stay still for about 1.5 seconds.\n";
  std::vector<htob::pose::Pose> offsets;
  offsets.reserve(kCalibrationSamples);
  for (int sample = 0; sample < kCalibrationSamples; ++sample) {
    PoseArray poses{};
    system->GetDeviceToAbsoluteTrackingPose(vr::TrackingUniverseStanding, 0.0f,
                                             poses.data(), static_cast<uint32_t>(poses.size()));
    const auto& trackerPose = poses[static_cast<size_t>(trackerIndex)];
    const auto& controllerPose = poses[static_cast<size_t>(controllerIndex)];
    if (!trackerPose.bPoseIsValid || !controllerPose.bPoseIsValid ||
        trackerPose.eTrackingResult != vr::TrackingResult_Running_OK ||
        controllerPose.eTrackingResult != vr::TrackingResult_Running_OK) {
      std::cerr << "Calibration cancelled: tracker or controller pose became invalid. No settings were changed.\n";
      return false;
    }
    const auto t = htob::pose::FromMatrix(trackerPose.mDeviceToAbsoluteTracking);
    const auto c = htob::pose::FromMatrix(controllerPose.mDeviceToAbsoluteTracking);
    if (htob::pose::Length(htob::pose::Sub(c.position, t.position)) < 0.015 &&
        htob::pose::AngularDistanceRadians(c.rotation, t.rotation) < 0.035) {
      std::cerr << "Controller and tracker report nearly identical poses. Calibration is unsafe; check that the hand override was released.\n";
      return false;
    }
    offsets.push_back(htob::pose::Relative(t, c));
    std::this_thread::sleep_for(kSampleInterval);
  }

  const auto medianPosition = htob::pose::MedianPosition(offsets);
  const auto meanRotation = htob::pose::MeanRotation(offsets);
  double maxPositionSpread = 0.0;
  double maxRotationSpread = 0.0;
  for (const auto& sample : offsets) {
    maxPositionSpread = std::max(maxPositionSpread,
        htob::pose::Length(htob::pose::Sub(sample.position, medianPosition)));
    maxRotationSpread = std::max(maxRotationSpread,
        htob::pose::AngularDistanceRadians(sample.rotation, meanRotation) * 180.0 / 3.14159265358979323846);
  }
  if (maxPositionSpread > kMaxPositionSpreadMeters || maxRotationSpread > kMaxRotationSpreadDegrees) {
    std::cerr << "Calibration rejected: relative pose moved too much (position spread "
              << std::fixed << std::setprecision(1) << maxPositionSpread * 100.0 << " cm, rotation spread "
              << maxRotationSpread << " deg). Keep the grip steady and try again.\n";
    return false;
  }

  const htob::pose::Pose result{medianPosition, meanRotation};
  if (!SaveOffset(settings, side, trackerSerial, controllerSerial, result,
                  maxPositionSpread, maxRotationSpread)) {
    std::cerr << "Could not save calibration to SteamVR settings.\n";
    return false;
  }
  const auto saved = ReadOffset(settings, side);
  const auto delta = htob::pose::Sub(saved.position, previous.position);
  const double rotationDeltaDegrees =
      htob::pose::AngularDistanceRadians(saved.rotation, previous.rotation) * 180.0 / 3.14159265358979323846;
  std::cout << "Calibration read-back confirmed. New XYZ: " << std::fixed << std::setprecision(4)
            << saved.position.x << ", " << saved.position.y << ", " << saved.position.z
            << " m; change from prior baseline: " << delta.x << ", " << delta.y << ", " << delta.z
            << " m; rotation change from prior baseline: " << std::setprecision(2) << rotationDeltaDegrees << " deg.\n";
  std::cout << "Calibration saved for the " << side << " hand. Position offset: "
            << std::fixed << std::setprecision(3) << result.position.x << ", "
            << result.position.y << ", " << result.position.z << " m.\n";
  return true;
}

bool ShowPreview(vr::IVRSystem* system, vr::IVRSettings* settings, const char* side) {
  std::string trackerSerial, controllerSerial, calibrationSerial, calibrationControllerSerial;
  if (!ReadSelectedSerials(settings, side, trackerSerial, controllerSerial)) return false;
  if (GetInt(settings, std::string(side) + "_calibration_version") < 1 ||
      !GetString(settings, kDriverSection, (std::string(side) + "_calibration_source_serial").c_str(), calibrationSerial) ||
      !GetString(settings, kDriverSection, (std::string(side) + "_calibration_controller_serial").c_str(), calibrationControllerSerial) ||
      calibrationSerial != trackerSerial || calibrationControllerSerial != controllerSerial) {
    std::cerr << "No calibration is active for the selected tracker.\n";
    return false;
  }
  CalibrationOverridePause overridePause(settings, side, trackerSerial);
  if (!overridePause.Ready()) return false;
  const int trackerIndex = FindDeviceIndex(system, trackerSerial, vr::TrackedDeviceClass_GenericTracker);
  const int controllerIndex = FindDeviceIndex(system, controllerSerial, vr::TrackedDeviceClass_Controller);
  htob::pose::Pose trackerPose, controllerPose;
  if (!GetLivePose(system, trackerIndex, trackerPose) || !GetLivePose(system, controllerIndex, controllerPose)) {
    std::cerr << "Preview unavailable: selected tracker or controller pose is invalid.\n";
    return false;
  }
  const auto corrected = htob::pose::Compose(trackerPose, ReadOffset(settings, side));
  const auto delta = htob::pose::Sub(corrected.position, controllerPose.position);
  const double positionError = htob::pose::Length(delta);
  const double rotationError = htob::pose::AngularDistanceRadians(corrected.rotation, controllerPose.rotation) * 180.0 / 3.14159265358979323846;
  if (!overridePause.Restore()) {
    std::cerr << "Could not restore the previous hand override after preview.\n";
    return false;
  }
  std::cout << std::fixed << std::setprecision(3)
            << side << " hand preview position: " << corrected.position.x << ", " << corrected.position.y << ", " << corrected.position.z << " m\n"
            << "Current controller target:  " << controllerPose.position.x << ", " << controllerPose.position.y << ", " << controllerPose.position.z << " m\n"
            << "Position error: " << positionError * 100.0 << " cm; rotation error: " << rotationError << " deg\n";
  return true;
}

void ListDevices(vr::IVRSystem* system, vr::IVRSettings* settings) {
  std::string leftTracker, rightTracker, leftController, rightController;
  GetString(settings, kDriverSection, "left_source_serial", leftTracker);
  GetString(settings, kDriverSection, "right_source_serial", rightTracker);
  GetString(settings, kDriverSection, "left_controller_serial", leftController);
  GetString(settings, kDriverSection, "right_controller_serial", rightController);
  const auto trackers = Enumerate(system, settings, vr::TrackedDeviceClass_GenericTracker);
  const auto controllers = Enumerate(system, settings, vr::TrackedDeviceClass_Controller);
  auto clean = [](std::string value) {
    std::replace(value.begin(), value.end(), '\t', ' ');
    std::replace(value.begin(), value.end(), '\r', ' ');
    std::replace(value.begin(), value.end(), '\n', ' ');
    return value;
  };
  for (const auto& device : trackers) {
    std::cout << "T\t" << clean(device.serial) << "\t" << clean(device.model) << "\t"
              << clean(device.currentHandOverride) << "\t" << (device.serial == leftTracker ? "L" : "")
              << "\t" << (device.serial == rightTracker ? "R" : "") << "\n";
  }
  for (const auto& device : controllers) {
    std::cout << "C\t" << clean(device.serial) << "\t" << clean(device.model) << "\t"
              << clean(device.role) << "\t" << (device.serial == leftController ? "L" : "")
              << "\t" << (device.serial == rightController ? "R" : "") << "\n";
  }
}

bool SaveSources(vr::IVRSettings* settings, const char* leftTracker, const char* rightTracker,
                 const char* leftController, const char* rightController) {
  if ((!std::string(leftTracker).empty() && std::string(leftTracker) == std::string(rightTracker)) ||
      (!std::string(leftController).empty() && std::string(leftController) == std::string(rightController))) {
    std::cerr << "Left and right devices must be distinct.\n";
    return false;
  }
  bool ok = SetString(settings, kDriverSection, "left_source_serial", leftTracker) &&
            SetString(settings, kDriverSection, "right_source_serial", rightTracker) &&
            SetString(settings, kDriverSection, "left_controller_serial", leftController) &&
            SetString(settings, kDriverSection, "right_controller_serial", rightController);
  if (!ok) std::cerr << "SteamVR could not save the selected devices.\n";
  return ok;
}

bool DetectTracker(vr::IVRSystem* system, vr::IVRSettings* settings,
                   const std::string& controllerSerial, const std::string& excludedSerial) {
  const int controllerIndex = FindDeviceIndex(system, controllerSerial, vr::TrackedDeviceClass_Controller);
  if (controllerIndex < 0) { std::cerr << "Selected controller is not connected.\n"; return false; }
  const auto trackers = Enumerate(system, settings, vr::TrackedDeviceClass_GenericTracker);
  std::vector<Device> candidates;
  for (const auto& tracker : trackers) if (tracker.serial != excludedSerial) candidates.push_back(tracker);
  if (candidates.empty()) { std::cerr << "No available Lighthouse trackers were found.\n"; return false; }

  std::vector<std::vector<htob::pose::Pose>> relativeSamples(candidates.size());
  std::vector<htob::pose::Pose> controllerSamples;
  constexpr int sampleCount = 150;
  for (int sample = 0; sample < sampleCount; ++sample) {
    PoseArray poses{};
    system->GetDeviceToAbsoluteTrackingPose(vr::TrackingUniverseStanding, 0.0f,
                                             poses.data(), static_cast<uint32_t>(poses.size()));
    const auto& controllerTrackedPose = poses[static_cast<size_t>(controllerIndex)];
    if (controllerTrackedPose.bPoseIsValid && controllerTrackedPose.eTrackingResult == vr::TrackingResult_Running_OK) {
      const auto controllerPose = htob::pose::FromMatrix(controllerTrackedPose.mDeviceToAbsoluteTracking);
      controllerSamples.push_back(controllerPose);
      for (size_t i = 0; i < candidates.size(); ++i) {
        const auto& trackerTrackedPose = poses[static_cast<size_t>(candidates[i].index)];
        if (!trackerTrackedPose.bPoseIsValid || trackerTrackedPose.eTrackingResult != vr::TrackingResult_Running_OK) continue;
        const auto trackerPose = htob::pose::FromMatrix(trackerTrackedPose.mDeviceToAbsoluteTracking);
        relativeSamples[i].push_back(htob::pose::Relative(controllerPose, trackerPose));
      }
    }
    std::this_thread::sleep_for(kSampleInterval);
  }

  if (controllerSamples.size() < 100) {
    std::cerr << "The controller pose was not available for enough samples.\n";
    return false;
  }
  const auto controllerMedian = htob::pose::MedianPosition(controllerSamples);
  const auto controllerMeanRotation = htob::pose::MeanRotation(controllerSamples);
  double controllerPositionSquared = 0.0, controllerRotationSquared = 0.0;
  for (const auto& pose : controllerSamples) {
    controllerPositionSquared += std::pow(htob::pose::Length(htob::pose::Sub(pose.position, controllerMedian)), 2.0);
    controllerRotationSquared += std::pow(htob::pose::AngularDistanceRadians(pose.rotation, controllerMeanRotation), 2.0);
  }
  const double controllerPositionRms = std::sqrt(controllerPositionSquared / controllerSamples.size());
  const double controllerRotationRms = std::sqrt(controllerRotationSquared / controllerSamples.size()) * (180.0 / 3.14159265358979323846);
  if (controllerPositionRms > 0.02 || controllerRotationRms > 6.0) {
    std::cerr << "The controller moved during tracker detection. Keep it still and move only the tracker.\n";
    return false;
  }

  struct CandidateScore { size_t index; double score; double positionRms; double rotationRms; };
  std::vector<CandidateScore> scores;
  constexpr double kRadiansToDegrees = 180.0 / 3.14159265358979323846;
  for (size_t i = 0; i < candidates.size(); ++i) {
    const auto& samples = relativeSamples[i];
    if (samples.size() < 100) continue;
    const auto medianPosition = htob::pose::MedianPosition(samples);
    std::vector<htob::pose::Pose> rotationSamples = samples;
    const auto meanRotation = htob::pose::MeanRotation(rotationSamples);
    double positionSquared = 0.0, rotationSquared = 0.0;
    for (const auto& pose : samples) {
      positionSquared += std::pow(htob::pose::Length(htob::pose::Sub(pose.position, medianPosition)), 2.0);
      rotationSquared += std::pow(htob::pose::AngularDistanceRadians(pose.rotation, meanRotation), 2.0);
    }
    const double positionRms = std::sqrt(positionSquared / samples.size());
    const double rotationRms = std::sqrt(rotationSquared / samples.size()) * kRadiansToDegrees;
    scores.push_back({i, positionRms / 0.04 + rotationRms / 10.0, positionRms, rotationRms});
  }
  if (scores.empty()) { std::cerr << "No tracker had enough valid tracking samples.\n"; return false; }
  std::sort(scores.begin(), scores.end(), [](const auto& a, const auto& b) { return a.score > b.score; });
  const auto& best = scores.front();
  const bool clearWinner = scores.size() == 1 || best.score > scores[1].score * 1.8 + 0.5;
  if ((best.positionRms < 0.035 && best.rotationRms < 10.0) || !clearWinner) {
    std::cerr << "Tracker movement was inconclusive. Move the tracker more clearly while keeping the controller still.\n";
    return false;
  }
  std::cout << "AUTO_DETECT|" << candidates[best.index].serial << "|"
            << std::fixed << std::setprecision(1) << best.positionRms * 100.0 << "|"
            << best.rotationRms << "\n";
  return true;
}
void ListStatus(vr::IVRSystem* system, vr::IVRSettings* settings) {
  bool overridesManaged = false;
  GetBool(settings, kSetupSection, kManagedKey, overridesManaged);
  std::cout << "OVERRIDES|" << (overridesManaged ? "enabled" : "restored") << "\n";
  for (const char* side : {"left", "right"}) {
    std::string trackerSerial, controllerSerial, calibrationSerial, calibrationControllerSerial;
    GetString(settings, kDriverSection, SourceKey(side, "source").c_str(), trackerSerial);
    GetString(settings, kDriverSection, SourceKey(side, "controller").c_str(), controllerSerial);
    GetString(settings, kDriverSection, (std::string(side) + "_calibration_source_serial").c_str(), calibrationSerial);
    GetString(settings, kDriverSection, (std::string(side) + "_calibration_controller_serial").c_str(), calibrationControllerSerial);
    const int trackerIndex = FindDeviceIndex(system, trackerSerial, vr::TrackedDeviceClass_GenericTracker);
    const int controllerIndex = FindDeviceIndex(system, controllerSerial, vr::TrackedDeviceClass_Controller);
    htob::pose::Pose ignored;
    const bool trackerValid = GetLivePose(system, trackerIndex, ignored);
    const bool controllerValid = GetLivePose(system, controllerIndex, ignored);
    const char* trackerState = trackerIndex < 0 ? "disconnected" : trackerValid ? "tracking" : "pose_invalid";
    const char* controllerState = controllerIndex < 0 ? "disconnected" : controllerValid ? "tracking" : "pose_invalid";
    const bool calibrated = GetInt(settings, std::string(side) + "_calibration_version") > 0 &&
                            calibrationSerial == trackerSerial && calibrationControllerSerial == controllerSerial;
    std::cout << (std::strcmp(side, "left") == 0 ? "LEFT" : "RIGHT") << "|" << trackerSerial << "|" << trackerState
              << "|" << controllerSerial << "|" << controllerState << "|" << (calibrated ? "active" : "missing") << "\n";
    std::cout << "ADJUSTMENT|" << side << "|" << std::setprecision(9)
              << GetFloat(settings, std::string(side) + "_adjustment_x") << "|"
              << GetFloat(settings, std::string(side) + "_adjustment_y") << "|"
              << GetFloat(settings, std::string(side) + "_adjustment_z") << "|"
              << GetFloat(settings, std::string(side) + "_adjustment_qw", 1.0f) << "|"
              << GetFloat(settings, std::string(side) + "_adjustment_qx") << "|"
              << GetFloat(settings, std::string(side) + "_adjustment_qy") << "|"
              << GetFloat(settings, std::string(side) + "_adjustment_qz") << "\n";
  }
}
void ShowStatus(vr::IVRSystem* system, vr::IVRSettings* settings) {
  bool overridesManaged = false;
  GetBool(settings, kSetupSection, kManagedKey, overridesManaged);
  std::cout << "Virtual hand override: " << (overridesManaged ? "enabled" : "restored") << "\n";
  for (const char* side : {"left", "right"}) {
    std::string trackerSerial, controllerSerial, calibrationSerial, calibrationControllerSerial;
    GetString(settings, kDriverSection, SourceKey(side, "source").c_str(), trackerSerial);
    GetString(settings, kDriverSection, SourceKey(side, "controller").c_str(), controllerSerial);
    GetString(settings, kDriverSection, (std::string(side) + "_calibration_source_serial").c_str(), calibrationSerial);
    GetString(settings, kDriverSection, (std::string(side) + "_calibration_controller_serial").c_str(), calibrationControllerSerial);
    const int trackerIndex = FindDeviceIndex(system, trackerSerial, vr::TrackedDeviceClass_GenericTracker);
    const int controllerIndex = FindDeviceIndex(system, controllerSerial, vr::TrackedDeviceClass_Controller);
    htob::pose::Pose ignored;
    const bool trackerValid = GetLivePose(system, trackerIndex, ignored);
    const bool controllerValid = GetLivePose(system, controllerIndex, ignored);
    const bool calibrated = GetInt(settings, std::string(side) + "_calibration_version") > 0 &&
                            calibrationSerial == trackerSerial && calibrationControllerSerial == controllerSerial;
    std::cout << side << " hand: tracker=" << (trackerSerial.empty() ? "not selected" : trackerSerial)
              << " (" << (trackerIndex < 0 ? "disconnected" : trackerValid ? "tracking" : "pose invalid") << ")"
              << "; controller=" << (controllerSerial.empty() ? "not selected" : controllerSerial)
              << " (" << (controllerIndex < 0 ? "disconnected" : controllerValid ? "tracking" : "pose invalid") << ")"
              << "; calibration=" << (calibrated ? "active" : "missing or source changed") << "\n";
  }
}

bool EnableOverrides(vr::IVRSettings* settings) {
  bool alreadyManaged = false;
  GetBool(settings, kSetupSection, kManagedKey, alreadyManaged);
  if (alreadyManaged) {
    std::cout << "This tool already enabled the overrides. Use --restore-overrides to undo them.\n";
    return true;
  }
  std::string oldLeft, oldRight;
  const bool hadLeft = GetString(settings, "TrackingOverrides", kLeftPath, oldLeft);
  const bool hadRight = GetString(settings, "TrackingOverrides", kRightPath, oldRight);
  if ((hadLeft && oldLeft != kLeftTarget) || (hadRight && oldRight != kRightTarget)) {
    std::cerr << "An existing override uses one of the virtual device paths. It was left unchanged.\n";
    return false;
  }
  bool oldActivate = false;
  const bool hadActivate = GetBool(settings, "steamvr", "activateMultipleDrivers", oldActivate);
  bool ok = SetBool(settings, kSetupSection, "left_override_existed", hadLeft) &&
            SetBool(settings, kSetupSection, "right_override_existed", hadRight) &&
            SetString(settings, kSetupSection, "left_override_original", oldLeft) &&
            SetString(settings, kSetupSection, "right_override_original", oldRight) &&
            SetBool(settings, kSetupSection, "activate_setting_existed", hadActivate) &&
            SetBool(settings, kSetupSection, "activate_setting_original", oldActivate);
  if (!ok) { std::cerr << "Could not save restore information; no override was changed.\n"; return false; }
  ok = SetString(settings, "TrackingOverrides", kLeftPath, kLeftTarget) &&
       SetString(settings, "TrackingOverrides", kRightPath, kRightTarget) &&
       SetBool(settings, "steamvr", "activateMultipleDrivers", true);
  if (!ok) {
    if (hadLeft) SetString(settings, "TrackingOverrides", kLeftPath, oldLeft); else RemoveKey(settings, "TrackingOverrides", kLeftPath);
    if (hadRight) SetString(settings, "TrackingOverrides", kRightPath, oldRight); else RemoveKey(settings, "TrackingOverrides", kRightPath);
    if (hadActivate) SetBool(settings, "steamvr", "activateMultipleDrivers", oldActivate); else RemoveKey(settings, "steamvr", "activateMultipleDrivers");
    std::cerr << "SteamVR rejected the override settings; previous values were restored.\n";
    return false;
  }
  if (!SetBool(settings, kSetupSection, kManagedKey, true)) {
    if (hadLeft) SetString(settings, "TrackingOverrides", kLeftPath, oldLeft); else RemoveKey(settings, "TrackingOverrides", kLeftPath);
    if (hadRight) SetString(settings, "TrackingOverrides", kRightPath, oldRight); else RemoveKey(settings, "TrackingOverrides", kRightPath);
    if (hadActivate) SetBool(settings, "steamvr", "activateMultipleDrivers", oldActivate); else RemoveKey(settings, "steamvr", "activateMultipleDrivers");
    std::cerr << "Could not save restore information; previous values restored.\n";
    return false;
  }
  std::cout << "TrackingOverrides added without replacing existing Lighthouse entries.\n"
            << "The override provides pose only. Use --restore-overrides to return to the prior settings.\n";
  return true;
}

bool RestoreOverrides(vr::IVRSettings* settings) {
  bool managed = false;
  GetBool(settings, kSetupSection, kManagedKey, managed);
  if (!managed) { std::cout << "No TrackingOverrides were changed by this tool.\n"; return true; }
  bool ok = true;
  for (const auto& entry : {std::pair<const char*, const char*>{kLeftPath, kLeftTarget}, {kRightPath, kRightTarget}}) {
    std::string current;
    if (!GetString(settings, "TrackingOverrides", entry.first, current) || current != entry.second) continue;
    const bool isLeft = std::strcmp(entry.first, kLeftPath) == 0;
    const char* existedKey = isLeft ? "left_override_existed" : "right_override_existed";
    const char* originalKey = isLeft ? "left_override_original" : "right_override_original";
    bool existed = false; std::string original;
    GetBool(settings, kSetupSection, existedKey, existed);
    GetString(settings, kSetupSection, originalKey, original);
    if (existed) ok = SetString(settings, "TrackingOverrides", entry.first, original) && ok;
    else RemoveKey(settings, "TrackingOverrides", entry.first);
  }
  bool active = false;
  if (GetBool(settings, "steamvr", "activateMultipleDrivers", active) && active) {
    bool had = false, prior = false;
    GetBool(settings, kSetupSection, "activate_setting_existed", had);
    GetBool(settings, kSetupSection, "activate_setting_original", prior);
    if (had) ok = SetBool(settings, "steamvr", "activateMultipleDrivers", prior) && ok;
    else RemoveKey(settings, "steamvr", "activateMultipleDrivers");
  }
  SetBool(settings, kSetupSection, kManagedKey, false);
  for (const char* key : {"left_override_existed", "right_override_existed", "left_override_original",
                          "right_override_original", "activate_setting_existed", "activate_setting_original"})
    RemoveKey(settings, kSetupSection, key);
  std::cout << (ok ? "Bridge overrides restored; existing Lighthouse entries remain.\n"
                   : "Some settings could not be restored. Check SteamVR configuration.\n");
  return ok;
}
}

int main(int argc, char** argv) {
  const std::string command = argc > 1 ? argv[1] : "--select-sources";
  const std::vector<std::string> commands = {"--select-sources", "--list-devices", "--set-sources", "--set-adjustment", "--status", "--ui-status", "--ui-refresh", "--detect-tracker",
      "--calibrate-left", "--calibrate-right", "--preview-left", "--preview-right",
      "--enable-overrides", "--restore-overrides", "--restore-calibration-overrides"};
  const bool setSourcesCommand = command == "--set-sources";
  const bool setOffsetCommand = command == "--set-adjustment";
  const bool detectTrackerCommand = command == "--detect-tracker";
  if (std::find(commands.begin(), commands.end(), command) == commands.end() ||
      (setSourcesCommand ? argc != 6 : setOffsetCommand ? argc != 10 : detectTrackerCommand ? argc != 4 : argc > 2)) {
    std::cerr << "Invalid bridge setup command.\n";
    return 1;
  }

  vr::EVRInitError initError = vr::VRInitError_None;
  vr::IVRSystem* system = vr::VR_Init(&initError, vr::VRApplication_Utility);
  if (!system || initError != vr::VRInitError_None) {
    std::cerr << "SteamVR is unavailable. Start SteamVR, then run setup again.\n";
    return 2;
  }
  auto* settings = vr::VRSettings();
  if (!settings) { std::cerr << "SteamVR settings are unavailable.\n"; vr::VR_Shutdown(); return 3; }

  bool ok = false;
  if (!CalibrationOverridePause::RestorePending(settings)) {
    std::cerr << "Could not recover a previous calibration override pause. Fix settings before continuing.\n";
    vr::VR_Shutdown();
    return 8;
  }
  if (command == "--restore-calibration-overrides") ok = true;
  else if (command == "--detect-tracker") ok = DetectTracker(system, settings, argv[2], argv[3]);
  else if (command == "--list-devices") { ListDevices(system, settings); ok = true; }
  else if (command == "--set-sources") ok = SaveSources(settings, argv[2], argv[3], argv[4], argv[5]);
  else if (command == "--set-adjustment") {
    if (std::string(argv[2]) != "left" && std::string(argv[2]) != "right") {
      std::cerr << "Offset side must be left or right.\n";
      ok = false;
    } else ok = SetManualAdjustment(settings, argv[2], argv + 3);
  }
  else if (command == "--select-sources") ok = ConfigureSources(system, settings);
  else if (command == "--status") { ShowStatus(system, settings); ok = true; }
  else if (command == "--ui-status") { ListStatus(system, settings); ok = true; }
  else if (command == "--ui-refresh") { ListDevices(system, settings); ListStatus(system, settings); ok = true; }
  else if (command == "--calibrate-left") ok = Calibrate(system, settings, "left");
  else if (command == "--calibrate-right") ok = Calibrate(system, settings, "right");
  else if (command == "--preview-left") ok = ShowPreview(system, settings, "left");
  else if (command == "--preview-right") ok = ShowPreview(system, settings, "right");
  else if (command == "--enable-overrides") ok = EnableOverrides(settings);
  else if (command == "--restore-overrides") ok = RestoreOverrides(settings);

  vr::VR_Shutdown();
  return ok ? 0 : 4;
}
