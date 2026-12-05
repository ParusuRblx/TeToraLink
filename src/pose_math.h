#pragma once

#include <algorithm>
#include <array>
#include <cmath>
#include <vector>
#include <utility>

namespace htob::pose {
struct Vec3 { double x = 0.0, y = 0.0, z = 0.0; };
struct Quat { double w = 1.0, x = 0.0, y = 0.0, z = 0.0; };
struct Pose { Vec3 position{}; Quat rotation{}; };

inline Vec3 Add(Vec3 a, Vec3 b) { return {a.x + b.x, a.y + b.y, a.z + b.z}; }
inline Vec3 Sub(Vec3 a, Vec3 b) { return {a.x - b.x, a.y - b.y, a.z - b.z}; }
inline Vec3 Scale(Vec3 a, double s) { return {a.x * s, a.y * s, a.z * s}; }
inline Vec3 Cross(Vec3 a, Vec3 b) {
  return {a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x};
}
inline double Length(Vec3 a) { return std::sqrt(a.x * a.x + a.y * a.y + a.z * a.z); }
inline double Dot(Quat a, Quat b) { return a.w * b.w + a.x * b.x + a.y * b.y + a.z * b.z; }
inline Quat Conjugate(Quat q) { return {q.w, -q.x, -q.y, -q.z}; }
inline Quat Normalize(Quat q) {
  const double n = std::sqrt(Dot(q, q));
  return n > 1e-12 ? Quat{q.w / n, q.x / n, q.y / n, q.z / n} : Quat{};
}
inline Quat Multiply(Quat a, Quat b) {
  return Normalize({a.w*b.w - a.x*b.x - a.y*b.y - a.z*b.z,
                    a.w*b.x + a.x*b.w + a.y*b.z - a.z*b.y,
                    a.w*b.y - a.x*b.z + a.y*b.w + a.z*b.x,
                    a.w*b.z + a.x*b.y - a.y*b.x + a.z*b.w});
}
inline Quat MultiplyRaw(Quat a, Quat b) {
  return {a.w*b.w - a.x*b.x - a.y*b.y - a.z*b.z,
          a.w*b.x + a.x*b.w + a.y*b.z - a.z*b.y,
          a.w*b.y - a.x*b.z + a.y*b.w + a.z*b.x,
          a.w*b.z + a.x*b.y - a.y*b.x + a.z*b.w};
}
inline Vec3 Rotate(Quat q, Vec3 v) {
  q = Normalize(q);
  const Quat p{0.0, v.x, v.y, v.z};
  const Quat r = MultiplyRaw(MultiplyRaw(q, p), Conjugate(q));
  return {r.x, r.y, r.z};
}
inline Pose Compose(Pose a, Pose b) {
  return {Add(a.position, Rotate(a.rotation, b.position)), Multiply(a.rotation, b.rotation)};
}
inline Pose Relative(Pose origin, Pose target) {
  const Quat inv = Conjugate(Normalize(origin.rotation));
  return {Rotate(inv, Sub(target.position, origin.position)), Multiply(inv, target.rotation)};
}
inline double AngularDistanceRadians(Quat a, Quat b) {
  return 2.0 * std::acos(std::clamp(std::abs(Dot(Normalize(a), Normalize(b))), 0.0, 1.0));
}

// Accepts any OpenVR-style 3x4 matrix (float or double elements).
template <typename Matrix>
inline Pose FromMatrix(const Matrix& m) {
  Quat q{};
  const double trace = m.m[0][0] + m.m[1][1] + m.m[2][2];
  if (trace > 0.0) {
    const double s = std::sqrt(trace + 1.0) * 2.0;
    q = {0.25*s, (m.m[2][1]-m.m[1][2])/s, (m.m[0][2]-m.m[2][0])/s, (m.m[1][0]-m.m[0][1])/s};
  } else if (m.m[0][0] > m.m[1][1] && m.m[0][0] > m.m[2][2]) {
    const double s = std::sqrt(1.0 + m.m[0][0] - m.m[1][1] - m.m[2][2]) * 2.0;
    q = {(m.m[2][1]-m.m[1][2])/s, 0.25*s, (m.m[0][1]+m.m[1][0])/s, (m.m[0][2]+m.m[2][0])/s};
  } else if (m.m[1][1] > m.m[2][2]) {
    const double s = std::sqrt(1.0 + m.m[1][1] - m.m[0][0] - m.m[2][2]) * 2.0;
    q = {(m.m[0][2]-m.m[2][0])/s, (m.m[0][1]+m.m[1][0])/s, 0.25*s, (m.m[1][2]+m.m[2][1])/s};
  } else {
    const double s = std::sqrt(1.0 + m.m[2][2] - m.m[0][0] - m.m[1][1]) * 2.0;
    q = {(m.m[1][0]-m.m[0][1])/s, (m.m[0][2]+m.m[2][0])/s, (m.m[1][2]+m.m[2][1])/s, 0.25*s};
  }
  return {{m.m[0][3], m.m[1][3], m.m[2][3]}, Normalize(q)};
}

inline double Median(std::vector<double> values) {
  if (values.empty()) return 0.0;
  const auto mid = values.begin() + values.size() / 2;
  std::nth_element(values.begin(), mid, values.end());
  const double upper = *mid;
  if (values.size() % 2) return upper;
  const auto lower = std::max_element(values.begin(), mid);
  return (*lower + upper) * 0.5;
}
inline Vec3 MedianPosition(const std::vector<Pose>& poses) {
  std::vector<double> xs, ys, zs;
  xs.reserve(poses.size()); ys.reserve(poses.size()); zs.reserve(poses.size());
  for (const auto& p : poses) { xs.push_back(p.position.x); ys.push_back(p.position.y); zs.push_back(p.position.z); }
  return {Median(std::move(xs)), Median(std::move(ys)), Median(std::move(zs))};
}
inline Quat MeanRotation(const std::vector<Pose>& poses) {
  if (poses.empty()) return {};
  const Quat reference = Normalize(poses.front().rotation);
  Quat sum{0.0, 0.0, 0.0, 0.0};
  for (const auto& p : poses) {
    Quat q = Normalize(p.rotation);
    if (Dot(reference, q) < 0.0) q = {-q.w, -q.x, -q.y, -q.z};
    sum.w += q.w; sum.x += q.x; sum.y += q.y; sum.z += q.z;
  }
  return Normalize(sum);
}
}  // namespace htob::pose
