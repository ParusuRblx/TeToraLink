#include "pose_math.h"

#include <cmath>
#include <iostream>
#include <vector>

namespace {
int failures = 0;
void Check(bool condition, const char* message) {
  if (!condition) { std::cerr << "FAIL: " << message << "\n"; ++failures; }
}
void Near(double actual, double expected, double tolerance, const char* message) {
  Check(std::abs(actual - expected) <= tolerance, message);
}
}

int main() {
  using namespace htob::pose;
  const double h = std::sqrt(0.5);
  const Pose source{{1.0, 2.0, 3.0}, {h, 0.0, h, 0.0}};
  const Pose offset{{0.0, 0.0, 0.2}, {h, h, 0.0, 0.0}};
  const Pose hand = Compose(source, offset);
  Near(hand.position.x, 1.2, 1e-9, "rotated offset x");
  Near(hand.position.y, 2.0, 1e-9, "rotated offset y");
  Near(hand.position.z, 3.0, 1e-9, "rotated offset z");
  Near(AngularDistanceRadians(Relative(source, hand).rotation, offset.rotation), 0.0, 1e-8,
       "relative rotation recovers calibration quaternion");
  const Pose recovered = Compose(source, Relative(source, hand));
  Near(Length(Sub(recovered.position, hand.position)), 0.0, 1e-9,
       "compose(relative) reconstructs target position");

  struct Matrix34 { float m[3][4]{}; } matrix{};
  matrix.m[0][0] = 0.0f; matrix.m[0][2] = 1.0f; matrix.m[0][3] = 4.0f;
  matrix.m[1][1] = 1.0f; matrix.m[1][3] = -2.0f;
  matrix.m[2][0] = -1.0f; matrix.m[2][2] = 0.0f; matrix.m[2][3] = 7.0f;
  const Pose fromMatrix = FromMatrix(matrix);
  Near(fromMatrix.position.x, 4.0, 1e-6, "matrix translation x");
  Near(fromMatrix.position.y, -2.0, 1e-6, "matrix translation y");
  Near(AngularDistanceRadians(fromMatrix.rotation, source.rotation), 0.0, 1e-6,
       "matrix rotation conversion");  std::vector<Pose> samples = {{{1.0, 0.0, 0.0}, {}}, {{1.02, 0.0, 0.0}, {}}, {{9.0, 0.0, 0.0}, {}}};
  Near(MedianPosition(samples).x, 1.02, 1e-9, "median position rejects an isolated outlier");
  std::vector<Pose> rotations = {{{}, {h, 0.0, 0.0, h}}, {{}, {-h, 0.0, 0.0, -h}}};
  Near(AngularDistanceRadians(MeanRotation(rotations), rotations[0].rotation), 0.0, 1e-8,
       "quaternion mean handles opposite quaternion signs");

  if (failures) return 1;
  std::cout << "Pose math checks passed.\n";
  return 0;
}
