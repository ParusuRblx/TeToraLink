cmake_minimum_required(VERSION 3.20)
project(hand_tracker_override_bridge LANGUAGES CXX RC)

if(NOT DEFINED OPENVR_SDK_ROOT)
  message(FATAL_ERROR "Set OPENVR_SDK_ROOT to the root of ValveSoftware/openvr (must contain headers/openvr_driver.h).")
endif()

set(BRIDGE_NAME "tetoralink")
set(BRIDGE_PACKAGE_DIR "${CMAKE_BINARY_DIR}/package/${BRIDGE_NAME}")
set(PACKAGE_TOOLS_DIR "${BRIDGE_PACKAGE_DIR}/tools")
file(TO_CMAKE_PATH "${CMAKE_SOURCE_DIR}/assets/TeToraLink.ico" APP_ICON_RESOURCE_PATH)
configure_file(assets/TeToraLink.rc.in "${CMAKE_BINARY_DIR}/TeToraLink.rc" @ONLY)

option(BUILD_TESTING "Build internal tests" OFF)

add_library(driver_${BRIDGE_NAME} SHARED src/driver.cpp)
target_compile_features(driver_${BRIDGE_NAME} PRIVATE cxx_std_17)
target_include_directories(driver_${BRIDGE_NAME} SYSTEM PRIVATE "${OPENVR_SDK_ROOT}/headers")
target_compile_definitions(driver_${BRIDGE_NAME} PRIVATE WIN32_LEAN_AND_MEAN NOMINMAX)
set_target_properties(driver_${BRIDGE_NAME} PROPERTIES
  PREFIX ""
  OUTPUT_NAME "driver_${BRIDGE_NAME}"
  RUNTIME_OUTPUT_DIRECTORY "${BRIDGE_PACKAGE_DIR}/bin/win64"
  RUNTIME_OUTPUT_DIRECTORY_RELEASE "${BRIDGE_PACKAGE_DIR}/bin/win64"
)

add_executable(bridge_setup src/setup.cpp)
target_compile_features(bridge_setup PRIVATE cxx_std_20)
target_include_directories(bridge_setup SYSTEM PRIVATE "${OPENVR_SDK_ROOT}/headers")
target_link_libraries(bridge_setup PRIVATE windowsapp "${OPENVR_SDK_ROOT}/lib/win64/openvr_api.lib")
set_target_properties(bridge_setup PROPERTIES
  RUNTIME_OUTPUT_DIRECTORY "${PACKAGE_TOOLS_DIR}"
  RUNTIME_OUTPUT_DIRECTORY_RELEASE "${PACKAGE_TOOLS_DIR}"
)

add_executable(bridge_launcher WIN32 src/launcher.cpp)
target_sources(bridge_launcher PRIVATE "${CMAKE_BINARY_DIR}/TeToraLink.rc")
target_compile_features(bridge_launcher PRIVATE cxx_std_17)
target_compile_definitions(bridge_launcher PRIVATE WIN32_LEAN_AND_MEAN NOMINMAX)
target_link_libraries(bridge_launcher PRIVATE shell32)
set_target_properties(bridge_launcher PROPERTIES
  OUTPUT_NAME "TeToraLink"
  RUNTIME_OUTPUT_DIRECTORY "${BRIDGE_PACKAGE_DIR}"
  RUNTIME_OUTPUT_DIRECTORY_RELEASE "${BRIDGE_PACKAGE_DIR}"
)

find_program(DOTNET_EXECUTABLE dotnet REQUIRED)
add_custom_target(bridge_app ALL
  COMMAND "${CMAKE_COMMAND}" -E env "LIB=" "DOTNET_CLI_TELEMETRY_OPTOUT=1" "${DOTNET_EXECUTABLE}" publish "${CMAKE_SOURCE_DIR}/src/ui/BridgeApp.csproj"
          --configuration Release --output "${PACKAGE_TOOLS_DIR}"
  COMMAND "${CMAKE_COMMAND}" -E copy_if_different
          "${CMAKE_SOURCE_DIR}/src/ui/bin/Release/net8.0-windows10.0.19041.0/win-x64/bridge_app.pri"
          "${PACKAGE_TOOLS_DIR}/bridge_app.pri"
  WORKING_DIRECTORY "${CMAKE_SOURCE_DIR}/src/ui"
  COMMENT "Publishing the WinUI 3 setup wizard"
  VERBATIM
)

if(MSVC)
  target_compile_options(driver_${BRIDGE_NAME} PRIVATE /W4 /permissive-)
  target_compile_options(bridge_setup PRIVATE /W4 /permissive-)
  target_compile_options(bridge_launcher PRIVATE /W4 /permissive-)
endif()

if(BUILD_TESTING)
  enable_testing()
  add_executable(pose_math_tests tests/unit/pose_math_tests.cpp)
  target_include_directories(pose_math_tests PRIVATE src)
  target_compile_features(pose_math_tests PRIVATE cxx_std_17)
  if(MSVC)
    target_compile_options(pose_math_tests PRIVATE /W4 /permissive-)
  endif()
  add_test(NAME pose_math_tests COMMAND pose_math_tests)
endif()

file(MAKE_DIRECTORY "${PACKAGE_TOOLS_DIR}")
configure_file(driver.vrdrivermanifest "${BRIDGE_PACKAGE_DIR}/driver.vrdrivermanifest" COPYONLY)
file(COPY resources DESTINATION "${BRIDGE_PACKAGE_DIR}")
configure_file("${CMAKE_SOURCE_DIR}/tools/install-driver.ps1" "${PACKAGE_TOOLS_DIR}/install-driver.ps1" COPYONLY)
configure_file("${CMAKE_SOURCE_DIR}/tools/remove-driver.ps1" "${PACKAGE_TOOLS_DIR}/remove-driver.ps1" COPYONLY)
configure_file("${CMAKE_SOURCE_DIR}/tools/start-or-install.ps1" "${PACKAGE_TOOLS_DIR}/start-or-install.ps1" COPYONLY)
configure_file("${CMAKE_SOURCE_DIR}/tools/check-uninstall-preconditions.ps1" "${PACKAGE_TOOLS_DIR}/check-uninstall-preconditions.ps1" COPYONLY)
configure_file("${CMAKE_SOURCE_DIR}/tools/register-driver-for-installer.ps1" "${PACKAGE_TOOLS_DIR}/register-driver-for-installer.ps1" COPYONLY)
configure_file("${CMAKE_SOURCE_DIR}/assets/TeToraLink.ico" "${PACKAGE_TOOLS_DIR}/TeToraLink.ico" COPYONLY)
file(MAKE_DIRECTORY "${BRIDGE_PACKAGE_DIR}/assets" "${BRIDGE_PACKAGE_DIR}/docs/images")
configure_file("${CMAKE_SOURCE_DIR}/assets/TeToraLink.svg" "${BRIDGE_PACKAGE_DIR}/assets/TeToraLink.svg" COPYONLY)
foreach(image dashboard.png setup.png calibration.png tracker-mount.png)
  configure_file("${CMAKE_SOURCE_DIR}/docs/images/${image}" "${BRIDGE_PACKAGE_DIR}/docs/images/${image}" COPYONLY)
endforeach()
configure_file(README.md "${BRIDGE_PACKAGE_DIR}/README.md" COPYONLY)
configure_file(README.en.md "${BRIDGE_PACKAGE_DIR}/README.en.md" COPYONLY)
configure_file(LICENSE "${BRIDGE_PACKAGE_DIR}/LICENSE" COPYONLY)
configure_file(THIRD_PARTY_NOTICES.md "${BRIDGE_PACKAGE_DIR}/THIRD_PARTY_NOTICES.md" COPYONLY)
configure_file("${OPENVR_SDK_ROOT}/bin/win64/openvr_api.dll" "${PACKAGE_TOOLS_DIR}/openvr_api.dll" COPYONLY)
