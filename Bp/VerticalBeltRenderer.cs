using System;
using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;

namespace DSPCalculator.Bp
{
    // Reconstruct only the roll of a twisted, near-radial belt when its mesh is built.
    // Cargo movement, colliders and save/network data keep the original path samples.
    internal static class VerticalBeltRenderer
    {
        // One value-type cache per mesh build. No state survives path edits or planet changes.
        private struct Span
        {
            internal int first, last, cursor;
            internal float roll;
            internal Quaternion frame;
            internal bool twisted;
        }

        // Only redirect pointRot[index] reads used by the belt anchors. Leave Unity's
        // interpolation and the original array alone, including during parallel loads.
        [HarmonyPatch(typeof(CargoTraffic), "AlterBeltRenderer")]
        [HarmonyTranspiler]
        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, ILGenerator generator)
        {
            var code = new List<CodeInstruction>(instructions);
            var field = AccessTools.Field(typeof(CargoPath), "pointRot");
            var reads = new List<int>();
            for (int i = 0; i < code.Count; i++)
            {
                if (code[i].opcode != OpCodes.Ldfld || !Equals(code[i].operand, field)) continue;
                if (i + 2 >= code.Count || !LoadsIndex(code[i + 1].opcode)
                    || code[i + 2].opcode != OpCodes.Ldelem || !Equals(code[i + 2].operand, typeof(Quaternion)))
                    return Unchanged(code);
                reads.Add(i);
            }
            // One exact lookup plus two lookups in the interpolated case.
            if (reads.Count != 3) return Unchanged(code);

            var cache = generator.DeclareLocal(typeof(Span));
            var sample = AccessTools.Method(typeof(VerticalBeltRenderer), "Sample");
            for (int r = reads.Count - 1; r >= 0; r--)
            {
                int i = reads[r];
                code[i].opcode = OpCodes.Nop;  // Keep the path instead of dereferencing pointRot.
                code[i].operand = null;
                code[i + 2].opcode = OpCodes.Ldloca;
                code[i + 2].operand = cache;
                code.Insert(i + 3, new CodeInstruction(OpCodes.Call, sample));
            }
            return code;
        }

        private static bool LoadsIndex(OpCode op)
        {
            return op == OpCodes.Ldloc || op == OpCodes.Ldloc_S || op == OpCodes.Ldloc_0
                || op == OpCodes.Ldloc_1 || op == OpCodes.Ldloc_2 || op == OpCodes.Ldloc_3;
        }

        private static IEnumerable<CodeInstruction> Unchanged(List<CodeInstruction> code)
        {
            DSPCalculatorPlugin.logger.LogWarning("Unexpected belt renderer layout. Skipping visual belt correction.");
            return code;
        }

        private static float SlopeSquared(CargoPath path, int i)
        {
            Vector3 pos = path.pointPos[i];
            float dot = Vector3.Dot(path.pointRot[i] * Vector3.forward, pos);
            return dot * dot / Mathf.Max(1f, pos.sqrMagnitude);
        }

        private static Quaternion Transport(Quaternion frame, Quaternion next)
        {
            return Quaternion.FromToRotation(frame * Vector3.forward, next * Vector3.forward) * frame;
        }

        private static void Inspect(CargoPath path, int i, ref Span span)
        {
            const int maxLength = 1024;
            const float slope = 0.25f * 0.25f;
            int a = i, b = i;
            while (a > 0 && i - a <= maxLength && SlopeSquared(path, a) > slope) a--;
            while (b < path.pathLength - 1 && b - a <= maxLength && SlopeSquared(path, b) > slope) b++;
            span.first = a;
            span.last = b;
            span.twisted = false;
            if (a == 0 || b >= path.pathLength - 1 || b - a < 8 || b - a > maxLength) return;

            bool vertical = false, flipped = false;
            var rot = path.pointRot;
            for (int k = a + 1; k <= b; k++)
            {
                vertical |= SlopeSquared(path, k) > 0.95f * 0.95f;
                // Quaternion dot is cos(half the turn). Ignore smooth or merely sloped runs.
                flipped |= Mathf.Abs(Quaternion.Dot(rot[k - 1], rot[k])) < 0.9396926f; // 40 degrees
            }
            if (!vertical || !flipped) return;

            Quaternion frame = rot[a];
            for (int k = a + 1; k <= b; k++)
            {
                // A genuine sharp direction change is not a roll discontinuity.
                if (Vector3.Dot(frame * Vector3.forward, rot[k] * Vector3.forward) < 0.8660254f) return;
                frame = Transport(frame, rot[k]);
            }
            span.roll = Vector3.SignedAngle(frame * Vector3.up, rot[b] * Vector3.up, rot[b] * Vector3.forward);
            span.frame = rot[a];
            span.cursor = a;
            span.twisted = true;
        }

        private static Quaternion Sample(CargoPath path, int i, ref Span span)
        {
            var rot = path.pointRot;
            if (i <= 0 || i >= path.pathLength - 1) return rot[i];
            if (i <= span.first || i >= span.last)
            {
                if (SlopeSquared(path, i) <= 0.25f * 0.25f) return rot[i];
                Inspect(path, i, ref span);
            }
            if (!span.twisted) return rot[i];

            if (i < span.cursor)
            {
                span.cursor = span.first;
                span.frame = rot[span.first];
            }
            while (span.cursor < i) span.frame = Transport(span.frame, rot[++span.cursor]);
            // Parallel transport gives a stable up vector even at an exactly radial
            // tangent. Blend the remaining roll so both horizontal ends stay fixed.
            float t = (i - span.first) / (float)(span.last - span.first);
            float angle = span.roll * t * t * (3f - 2f * t);
            return span.frame * Quaternion.AngleAxis(angle, Vector3.forward);
        }
    }
}
