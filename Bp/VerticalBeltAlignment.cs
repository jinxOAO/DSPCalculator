using System;
using System.Collections.Generic;
using UnityEngine;

namespace DSPCalculator.Bp
{
    // A radial belt has no well-defined horizontal tangent. Give consecutive
    // nodes a small, consistent heading from the lower run towards the upper run.
    internal static class VerticalBeltAlignment
    {
        private static bool IsBelt(BlueprintBuilding b)
        {
            return b != null && b.itemId >= 2001 && b.itemId <= 2003;
        }

        private static Vector2 XY(BlueprintBuilding b)
        {
            return new Vector2(b.localOffset_x, b.localOffset_y);
        }

        private static bool SameLevel(BlueprintBuilding a, BlueprintBuilding b)
        {
            return IsBelt(a) && IsBelt(b) && a.areaIndex == b.areaIndex
                && Mathf.Abs(a.localOffset_z - b.localOffset_z) < 0.002f;
        }

        private static bool IsRiser(BlueprintBuilding a, BlueprintBuilding b)
        {
            if (!IsBelt(a) || !IsBelt(b) || a.areaIndex != b.areaIndex || a.outputToSlot != 1) return false;
            float dz = Mathf.Abs(a.localOffset_z - b.localOffset_z);
            // Blackbox bridges have a half-level step at the top. Allow the
            // existing small XY offsets added by the layer connector.
            return (Mathf.Abs(dz - 1f) < 0.002f || Mathf.Abs(dz - 0.5f) < 0.002f)
                && (XY(a) - XY(b)).sqrMagnitude < 0.029f;
        }

        internal static void Apply(BlueprintBuilding[] buildings)
        {
            // Record only unambiguous inputs. Side-loading junctions are not risers.
            var input = new Dictionary<BlueprintBuilding, BlueprintBuilding>();
            foreach (var belt in buildings)
            {
                if (!IsBelt(belt) || !IsBelt(belt.outputObj)) continue;
                var next = belt.outputObj;
                input[next] = belt.outputToSlot == 1 && !input.ContainsKey(next) ? belt : null;
            }

            var nodes = new List<BlueprintBuilding>();
            var edits = new Dictionary<BlueprintBuilding, Vector2>();
            foreach (var first in buildings)
            {
                if (!IsBelt(first) || !IsRiser(first, first.outputObj)) continue;
                if (!input.TryGetValue(first, out var source) || !SameLevel(source, first)) continue;

                nodes.Clear();
                nodes.Add(first);
                var current = first;
                int sign = Math.Sign(first.outputObj.localOffset_z - first.localOffset_z);
                while (IsRiser(current, current.outputObj))
                {
                    var next = current.outputObj;
                    if (!input.TryGetValue(next, out var prev) || prev != current
                        || Math.Sign(next.localOffset_z - current.localOffset_z) != sign) break;
                    nodes.Add(next);
                    current = next;
                }

                var target = current.outputObj;
                if (nodes.Count < 2 || !SameLevel(current, target) || current.outputToSlot != 1) continue;
                if (sign < 0)
                {
                    nodes.Reverse();
                    var swap = target;
                    target = source;
                    source = swap;
                }
                Align(nodes, source, target, sign > 0, edits);
            }

            // Read every tangent from the original geometry before changing any of it.
            foreach (var edit in edits)
            {
                var b = edit.Key;
                b.localOffset_x = b.localOffset_x2 = edit.Value.x;
                b.localOffset_y = b.localOffset_y2 = edit.Value.y;
            }
        }

        private static void Align(List<BlueprintBuilding> nodes, BlueprintBuilding source,
            BlueprintBuilding target, bool ascending, Dictionary<BlueprintBuilding, Vector2> edits)
        {
            int steps = nodes.Count - 1;
            var bottom = nodes[0];
            var top = nodes[steps];
            Vector2 origin = XY(bottom);
            if ((origin - XY(top)).sqrMagnitude > 0.000004f) return;
            Vector2 start = origin - XY(source);
            Vector2 end = XY(target) - origin;
            if (start.sqrMagnitude < 0.15f || end.sqrMagnitude < 0.15f) return;

            // A ground-level spray feeder may both climb and turn in just one
            // step. Put each tangent on its own straight run, inside its cell.
            if (steps == 1 && ascending && bottom.localOffset_z == 0 && top.localOffset_z == 1
                && bottom.inputObj == null && top.inputObj == null
                && start.sqrMagnitude > 0.95f && end.sqrMagnitude > 0.95f
                && Mathf.Abs(Vector2.Dot(start.normalized, end.normalized)) < 0.01f)
            {
                edits[bottom] = origin - start.normalized * 0.30f;
                edits[top] = origin + end.normalized * 0.30f;
                return;
            }

            // Keep the lower port fixed and bound the total horizontal travel
            // of a multi-level riser to 0.11 grid cells, regardless of height.
            float angle = Mathf.Atan2(start.y, start.x);
            float turn = Mathf.Atan2(start.x * end.y - start.y * end.x, Vector2.Dot(start, end));
            float step = Mathf.Min(0.023f, 0.11f / steps);
            Vector2 pos = origin;
            for (int i = 1; i <= steps; i++)
            {
                float a = angle + turn * (steps == 1 ? 0.5f : (float)(i - 1) / (steps - 1));
                pos += new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * step;
                edits[nodes[i]] = pos;
            }
        }
    }
}
