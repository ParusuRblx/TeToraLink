#include <openvr_driver.h>

#include <array>
#include <cmath>
#include <chrono>
#include <cstdio>
#include <cstring>
#include <ctime>
#include <string>
#include <sstream>
#include "pose_math.h"

namespace {
constexpr char kDriverName[] = "driver_handtracker_override_bridge";
constexpr char kLeftVirtualSerial[] = "HTOB-LEFT-001";
constexpr char kRightVirtualSerial[] = "HTOB-RIGHT-001";
constexpr uint32_t kDeviceCount = vr::k_unMaxTrackedDeviceCount;
// Give SteamVR a small, explicitly timestamped lead so fast hand movement is
// not always rendered from a pose that is already a frame behind.
constexpr double kPosePredictionSeconds = 0.025;
constexpr auto kMissingSourceGrace = std::chrono::milliseconds(1500);

void Log(const char* message) {
  if (auto* log = vr::VRDriverLog()) log->Log(message);
}

std::string Setting(const std::string& key) {
  char value[256]{};
  vr::EVRSettingsError error = vr::VRSettingsError_None;
  vr::VRSettings()->GetString(kDriverName, key.c_str(), value, sizeof(value), &error);
  return error == vr::VRSettingsError_None ? value : std::string{};
}

float SettingFloat(const std::string& key, float fallback = 0.0f) {
  vr::EVRSettingsError error = vr::VRSettingsError_None;
  const float value = vr::VRSettings()->GetFloat(kDriverName, key.c_str(), &error);
  return error == vr::VRSettingsError_None ? value : fallback;
}

int32_t SettingInt(const std::string& key, int32_t fallback = 0) {
  vr::EVRSettingsError error = vr::VRSettingsError_None;
  const int32_t value = vr::VRSettings()->GetInt32(kDriverName, key.c_str(), &error);
  return error == vr::VRSettingsError_None ? value : fallback;
}

class VirtualTracker final : public vr::ITrackedDeviceServerDriver {
 public:
  VirtualTracker(const char* serial, const char* sourceSetting, const char* label)
      : serial_(serial), sourceSetting_(sourceSetting), label_(label) {}

  vr::EVRInitError Activate(uint32_t objectId) override {
    index_ = objectId;
    const auto container = vr::VRProperties()->TrackedDeviceToPropertyContainer(objectId);
    vr::VRProperties()->SetStringProperty(container, vr::Prop_SerialNumber_String, serial_);
    vr::VRProperties()->SetStringProperty(container, vr::Prop_ModelNumber_String, "HTOB Virtual Hand Tracker");
    vr::VRProperties()->SetStringProperty(container, vr::Prop_ManufacturerName_String, "TeTora Link");
    vr::VRProperties()->SetStringProperty(container, vr::Prop_RenderModelName_String, "generic_tracker");
    vr::VRProperties()->SetBoolProperty(container, vr::Prop_WillDriftInYaw_Bool, false);
    sourceSerial_ = Setting(sourceSetting_);
    sourceIndex_ = vr::k_unTrackedDeviceIndexInvalid;
    Log((std::string("Activated ") + label_ + " virtual tracker; source serial=" +
         (sourceSerial_.empty() ? "<unset>" : sourceSerial_)).c_str());
    return vr::VRInitError_None;
  }

  void Deactivate() override {
    index_ = vr::k_unTrackedDeviceIndexInvalid;
    sourceIndex_ = vr::k_unTrackedDeviceIndexInvalid;
  }
  void EnterStandby() override {}
  void* GetComponent(const char*) override { return nullptr; }
  void DebugRequest(const char*, char* response, uint32_t size) override {
    if (size) response[0] = '\0';
  }
  vr::DriverPose_t GetPose() override { return pose_; }

  void Update(const std::array<vr::TrackedDevicePose_t, kDeviceCount>& poses) {
    if (index_ == vr::k_unTrackedDeviceIndexInvalid) return;
    const auto pauseUntil = SettingInt(std::string(label_) + "_calibration_pause_until");
    const auto nowUnix = std::chrono::system_clock::to_time_t(std::chrono::system_clock::now());
    if (pauseUntil > 0 && static_cast<std::time_t>(pauseUntil) > nowUnix) {
      SetStatus("temporarily paused for calibration");
      InvalidatePose();
      return;
    }
    const auto configuredSerial = Setting(sourceSetting_);
    if (configuredSerial != sourceSerial_) {
      sourceSerial_ = configuredSerial;
      sourceIndex_ = vr::k_unTrackedDeviceIndexInvalid;
      hasLastGoodPose_ = false;
      lastGoodPoseTime_ = {};
      Log((std::string(label_) + " source serial changed to " + (sourceSerial_.empty() ? "<unset>" : sourceSerial_)).c_str());
    }
    const auto sourceIndex = FindSource();
    if (sourceSerial_.empty()) {
      SetStatus("no source serial configured");
      HandleSourceUnavailable(false);
      return;
    }
    if (sourceIndex == vr::k_unTrackedDeviceIndexInvalid) {
      SetStatus("configured source serial is not present");
      HandleSourceUnavailable(true);
      return;
    }
    const auto& source = poses[sourceIndex];
    if (!source.bDeviceIsConnected) {
      SetStatus("source device disconnected; waiting for reconnection");
      HandleSourceUnavailable(true);
      return;
    }
    if (!source.bPoseIsValid || source.eTrackingResult != vr::TrackingResult_Running_OK) {
      SetStatus("source tracking lost; holding last pose until tracking returns");
      // Lighthouse tracking can disappear briefly behind the body or furniture.
      // Keep the last known pose connected instead of dropping the override on
      // the first bad frame; zero velocity prevents extrapolating stale motion.
      PublishHeldPose(vr::TrackingResult_Running_OutOfRange);
      return;
    }

    const std::string calibrationSerial = Setting(std::string(label_) + "_calibration_source_serial");
    const std::string calibrationControllerSerial = Setting(std::string(label_) + "_calibration_controller_serial");
    const std::string configuredControllerSerial = Setting(std::string(label_) + "_controller_serial");
    const bool calibrated = SettingInt(std::string(label_) + "_calibration_version") > 0 &&
                            calibrationControllerSerial == configuredControllerSerial;
    htob::pose::Pose calibrationOffset{};
    htob::pose::Pose additionalOffset{};
    if (calibrated && calibrationSerial == sourceSerial_) {
      calibrationOffset.position = {SettingFloat(std::string(label_) + "_offset_x"),
                                    SettingFloat(std::string(label_) + "_offset_y"),
                                    SettingFloat(std::string(label_) + "_offset_z")};
      calibrationOffset.rotation = htob::pose::Normalize({
          SettingFloat(std::string(label_) + "_offset_qw", 1.0f),
          SettingFloat(std::string(label_) + "_offset_qx"),
          SettingFloat(std::string(label_) + "_offset_qy"),
          SettingFloat(std::string(label_) + "_offset_qz")});
      additionalOffset.position = {SettingFloat(std::string(label_) + "_adjustment_x"),
                                   SettingFloat(std::string(label_) + "_adjustment_y"),
                                   SettingFloat(std::string(label_) + "_adjustment_z")};
      additionalOffset.rotation = htob::pose::Normalize({
          SettingFloat(std::string(label_) + "_adjustment_qw", 1.0f),
          SettingFloat(std::string(label_) + "_adjustment_qx"),
          SettingFloat(std::string(label_) + "_adjustment_qy"),
          SettingFloat(std::string(label_) + "_adjustment_qz")});
      const std::array<double, 6> loggedPositions{
          calibrationOffset.position.x, calibrationOffset.position.y, calibrationOffset.position.z,
          additionalOffset.position.x, additionalOffset.position.y, additionalOffset.position.z};
      if (!hasLoggedPoseConfig_ || configuredControllerSerial != lastLoggedControllerSerial_ ||
          sourceSerial_ != lastLoggedSourceSerial_ || loggedPositions != lastLoggedPositions_) {
        std::ostringstream config;
        config << label_ << " pose config: controller=" << configuredControllerSerial
               << ", source=" << sourceSerial_ << ", calibration XYZ(m)="
               << calibrationOffset.position.x << "," << calibrationOffset.position.y << "," << calibrationOffset.position.z
               << ", adjustment XYZ(m)=" << additionalOffset.position.x << "," << additionalOffset.position.y << "," << additionalOffset.position.z;
        const auto message = config.str();
        Log(message.c_str());
        lastLoggedControllerSerial_ = configuredControllerSerial;
        lastLoggedSourceSerial_ = sourceSerial_;
        lastLoggedPositions_ = loggedPositions;
        hasLoggedPoseConfig_ = true;
      }
      SetStatus("source tracking; calibration and additional adjustment active");
    } else if (calibrated && !calibrationSerial.empty()) {
      SetStatus("calibration source mismatch; offset disabled");
    } else {
      SetStatus("source tracking; no calibration offset");
    }

    const auto sourcePose = htob::pose::FromMatrix(source.mDeviceToAbsoluteTracking);
    const auto totalOffset = htob::pose::Compose(calibrationOffset, additionalOffset);
    const auto handPose = htob::pose::Compose(sourcePose, totalOffset);
    const htob::pose::Vec3 sourceVelocity{source.vVelocity.v[0], source.vVelocity.v[1], source.vVelocity.v[2]};
    const htob::pose::Vec3 angularVelocity{source.vAngularVelocity.v[0], source.vAngularVelocity.v[1], source.vAngularVelocity.v[2]};
    const auto worldOffset = htob::pose::Rotate(sourcePose.rotation, totalOffset.position);
    const auto handVelocity = htob::pose::Add(sourceVelocity, htob::pose::Cross(angularVelocity, worldOffset));

    pose_ = {};
    pose_.poseTimeOffset = kPosePredictionSeconds;
    pose_.qWorldFromDriverRotation = {1, 0, 0, 0};
    pose_.qDriverFromHeadRotation = {1, 0, 0, 0};
    // Submit the pose at the time represented by the prediction. SteamVR uses
    // poseTimeOffset to align it with the render time, avoiding an unmarked
    // manual position lead that would be predicted a second time.
    pose_.vecPosition[0] = handPose.position.x + handVelocity.x * kPosePredictionSeconds;
    pose_.vecPosition[1] = handPose.position.y + handVelocity.y * kPosePredictionSeconds;
    pose_.vecPosition[2] = handPose.position.z + handVelocity.z * kPosePredictionSeconds;
    const double angularSpeed = htob::pose::Length(angularVelocity);
    auto predictedRotation = handPose.rotation;
    if (angularSpeed > 1e-6) {
      const double halfAngle = angularSpeed * kPosePredictionSeconds * 0.5;
      const double scale = std::sin(halfAngle) / angularSpeed;
      const htob::pose::Quat worldDelta{std::cos(halfAngle), angularVelocity.x * scale,
                                        angularVelocity.y * scale, angularVelocity.z * scale};
      predictedRotation = htob::pose::Multiply(worldDelta, handPose.rotation);
    }
    pose_.qRotation = {predictedRotation.w, predictedRotation.x, predictedRotation.y, predictedRotation.z};
    pose_.vecVelocity[0] = handVelocity.x;
    pose_.vecVelocity[1] = handVelocity.y;
    pose_.vecVelocity[2] = handVelocity.z;
    pose_.vecAngularVelocity[0] = angularVelocity.x;
    pose_.vecAngularVelocity[1] = angularVelocity.y;
    pose_.vecAngularVelocity[2] = angularVelocity.z;
    pose_.result = source.eTrackingResult;
    pose_.deviceIsConnected = true;
    pose_.poseIsValid = true;
    lastGoodPose_ = pose_;
    hasLastGoodPose_ = true;
    lastGoodPoseTime_ = std::chrono::steady_clock::now();
    vr::VRServerDriverHost()->TrackedDevicePoseUpdated(index_, pose_, sizeof(pose_));
  }

 private:
  void HandleSourceUnavailable(bool sourceMissing) {
    if (sourceMissing && hasLastGoodPose_ &&
        std::chrono::steady_clock::now() - lastGoodPoseTime_ > kMissingSourceGrace) {
      InvalidatePose();
      return;
    }
    PublishHeldPose(vr::TrackingResult_Running_OutOfRange);
  }

  void PublishHeldPose(vr::ETrackingResult result) {
    if (!hasLastGoodPose_) {
      InvalidatePose();
      return;
    }
    pose_ = lastGoodPose_;
    pose_.poseTimeOffset = 0.0;
    pose_.vecVelocity[0] = pose_.vecVelocity[1] = pose_.vecVelocity[2] = 0.0;
    pose_.vecAngularVelocity[0] = pose_.vecAngularVelocity[1] = pose_.vecAngularVelocity[2] = 0.0;
    pose_.result = result;
    pose_.poseIsValid = true;
    pose_.deviceIsConnected = true;
    vr::VRServerDriverHost()->TrackedDevicePoseUpdated(index_, pose_, sizeof(pose_));
  }

  void InvalidatePose() {
    pose_ = {};
    pose_.result = vr::TrackingResult_Uninitialized;
    pose_.deviceIsConnected = false;
    pose_.poseIsValid = false;
    vr::VRServerDriverHost()->TrackedDevicePoseUpdated(index_, pose_, sizeof(pose_));
  }

  void SetStatus(const char* status) {
    if (status_ != status) {
      status_ = status;
      Log((std::string(label_) + " status: " + status_).c_str());
    }
  }

  vr::TrackedDeviceIndex_t FindSource() {
    if (sourceSerial_.empty()) return vr::k_unTrackedDeviceIndexInvalid;
    if (vr::VRProperties() == nullptr) return vr::k_unTrackedDeviceIndexInvalid;
    // Reuse the prior runtime index when it still maps to the configured serial.
    // A reconnect or index reassignment falls through to a fresh scan.
    if (sourceIndex_ != vr::k_unTrackedDeviceIndexInvalid) {
      const auto container = vr::VRProperties()->TrackedDeviceToPropertyContainer(sourceIndex_);
      if (container != vr::k_ulInvalidPropertyContainer) {
        vr::ETrackedPropertyError error = vr::TrackedProp_Success;
        const auto serial = vr::VRProperties()->GetStringProperty(container, vr::Prop_SerialNumber_String, &error);
        if (error == vr::TrackedProp_Success && serial == sourceSerial_) return sourceIndex_;
      }
      sourceIndex_ = vr::k_unTrackedDeviceIndexInvalid;
    }
    // Properties supply the stable serial-to-runtime-index association; never fall back to a different device.
    for (uint32_t i = 0; i < kDeviceCount; ++i) {
      auto container = vr::VRProperties()->TrackedDeviceToPropertyContainer(i);
      if (container == vr::k_ulInvalidPropertyContainer) continue;
      vr::ETrackedPropertyError error = vr::TrackedProp_Success;
      auto serial = vr::VRProperties()->GetStringProperty(container, vr::Prop_SerialNumber_String, &error);
      if (error == vr::TrackedProp_Success && serial == sourceSerial_) {
        sourceIndex_ = i;
        return i;
      }
    }
    return vr::k_unTrackedDeviceIndexInvalid;
  }

  const char* serial_;
  const char* sourceSetting_;
  const char* label_;
  std::string sourceSerial_;
  std::string status_;
  std::string lastLoggedControllerSerial_;
  std::string lastLoggedSourceSerial_;
  std::array<double, 6> lastLoggedPositions_{};
  bool hasLoggedPoseConfig_ = false;
  vr::TrackedDeviceIndex_t sourceIndex_ = vr::k_unTrackedDeviceIndexInvalid;
  vr::TrackedDeviceIndex_t index_ = vr::k_unTrackedDeviceIndexInvalid;
  vr::DriverPose_t pose_{};
  vr::DriverPose_t lastGoodPose_{};
  bool hasLastGoodPose_ = false;
  std::chrono::steady_clock::time_point lastGoodPoseTime_{};
};

class Provider final : public vr::IServerTrackedDeviceProvider {
 public:
  vr::EVRInitError Init(vr::IVRDriverContext* context) override {
    VR_INIT_SERVER_DRIVER_CONTEXT(context);
    left_ = new VirtualTracker(kLeftVirtualSerial, "left_source_serial", "left");
    right_ = new VirtualTracker(kRightVirtualSerial, "right_source_serial", "right");
    if (!vr::VRServerDriverHost()->TrackedDeviceAdded(kLeftVirtualSerial, vr::TrackedDeviceClass_GenericTracker, left_) ||
        !vr::VRServerDriverHost()->TrackedDeviceAdded(kRightVirtualSerial, vr::TrackedDeviceClass_GenericTracker, right_)) {
      Log("Failed to register one or more virtual trackers");
      return vr::VRInitError_Driver_Failed;
    }
    Log("TeTora Link initialized");
    return vr::VRInitError_None;
  }
  void Cleanup() override {
    delete left_; left_ = nullptr;
    delete right_; right_ = nullptr;
    VR_CLEANUP_SERVER_DRIVER_CONTEXT();
  }
  const char* const* GetInterfaceVersions() override { return vr::k_InterfaceVersions; }
  void RunFrame() override {
    std::array<vr::TrackedDevicePose_t, kDeviceCount> poses{};
    vr::VRServerDriverHost()->GetRawTrackedDevicePoses(0.0f, poses.data(), static_cast<uint32_t>(poses.size()));
    if (left_) left_->Update(poses);
    if (right_) right_->Update(poses);
  }
  bool ShouldBlockStandbyMode() override { return false; }
  void EnterStandby() override {}
  void LeaveStandby() override {}
 private:
  VirtualTracker* left_ = nullptr;
  VirtualTracker* right_ = nullptr;
};

Provider g_provider;
}  // namespace

extern "C" __declspec(dllexport) void* HmdDriverFactory(const char* name, int* returnCode) {
  if (std::strcmp(name, vr::IServerTrackedDeviceProvider_Version) == 0) {
    if (returnCode) *returnCode = vr::VRInitError_None;
    return &g_provider;
  }
  if (returnCode) *returnCode = vr::VRInitError_Init_InterfaceNotFound;
  return nullptr;
}
