cmake_minimum_required(VERSION 3.20)
project(hand_tracker_override_bridge LANGUAGES CXX)

if(NOT DEFINED OPENVR_SDK_ROOT)
  message(FATAL_ERROR "Set OPENVR_SDK_ROOT to the root of ValveSoftware/openvr (must contain headers/openvr_driver.h).")
endif()

set(BRIDGE_NAME "handtracker_override_bridge")
set(BRIDGE_PACKAGE_DIR "${CMAKE_BINARY_DIR}/package/${BRIDGE_NAME}")
set(PACKAGE_TOOLS_DIR "${BRIDGE_PACKAGE_DIR}/tools")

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
target_compile_features(bridge_setup PRIVATE cxx_std_17)
target_include_directories(bridge_setup SYSTEM PRIVATE "${OPENVR_SDK_ROOT}/headers")
target_link_libraries(bridge_setup PRIVATE "${OPENVR_SDK_ROOT}/lib/win64/openvr_api.lib")
set_target_properties(bridge_setup PROPERTIES
  RUNTIME_OUTPUT_DIRECTORY "${PACKAGE_TOOLS_DIR}"
  RUNTIME_OUTPUT_DIRECTORY_RELEASE "${PACKAGE_TOOLS_DIR}"
)

find_program(DOTNET_EXECUTABLE dotnet REQUIRED)
add_custom_target(bridge_app ALL
  COMMAND "${CMAKE_COMMAND}" -E env "LIB=" "${DOTNET_EXECUTABLE}" publish "${CMAKE_SOURCE_DIR}/src/ui/BridgeApp.csproj"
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
endif()

enable_testing()
add_executable(pose_math_tests tests/pose_math_tests.cpp)
target_include_directories(pose_math_tests PRIVATE src)
target_compile_features(pose_math_tests PRIVATE cxx_std_17)
if(MSVC)
  target_compile_options(pose_math_tests PRIVATE /W4 /permissive-)
endif()
add_test(NAME pose_math_tests COMMAND pose_math_tests)

file(MAKE_DIRECTORY "${PACKAGE_TOOLS_DIR}")
configure_file(driver.vrdrivermanifest "${BRIDGE_PACKAGE_DIR}/driver.vrdrivermanifest" COPYONLY)
file(COPY resources DESTINATION "${BRIDGE_PACKAGE_DIR}")
file(COPY tools DESTINATION "${BRIDGE_PACKAGE_DIR}")
configure_file(README.md "${BRIDGE_PACKAGE_DIR}/README.md" COPYONLY)
configure_file(PHASE0_TEST.md "${BRIDGE_PACKAGE_DIR}/PHASE0_TEST.md" COPYONLY)
configure_file(PHASE2_TEST.md "${BRIDGE_PACKAGE_DIR}/PHASE2_TEST.md" COPYONLY)
configure_file(00_README.txt "${BRIDGE_PACKAGE_DIR}/00_README.txt" COPYONLY)
configure_file(01_InstallDriver.cmd "${BRIDGE_PACKAGE_DIR}/01_InstallDriver.cmd" COPYONLY)
configure_file(02_StartApp.cmd "${BRIDGE_PACKAGE_DIR}/02_StartApp.cmd" COPYONLY)
configure_file(03_RemoveDriver.cmd "${BRIDGE_PACKAGE_DIR}/03_RemoveDriver.cmd" COPYONLY)
configure_file("${OPENVR_SDK_ROOT}/bin/win64/openvr_api.dll" "${PACKAGE_TOOLS_DIR}/openvr_api.dll" COPYONLY)
