using BLMapCheck.Classes.Helper;
using BLMapCheck.Classes.Results;
using Parser.Map.Difficulty.V3.Base;
using Parser.Map.Difficulty.V3.Grid;
using System;
using System.Collections.Generic;
using System.Linq;

namespace BLMapCheck.BeatmapScanner.CriteriaCheck.Difficulty.Optional
{
    // The results are placed on the note at the arc end, the plugin can't put comments on arcs
    internal class ArcConsistency
    {
        // Flag arc heads and tails that aren't attached to a note
        public static void CheckAttachment(CheckContext ctx, List<Arc> arcs, List<Note> notes, List<Bomb> bombs)
        {
            // Arcs connected to bombs are already an error
            bool OnBomb(int x, int y, float beat) => bombs.Any(b => Same(b, x, y, beat));

            foreach (var arc in arcs ?? new())
            {
                if (OnNote(notes, arc.x, arc.y, arc.Beats) == null && !OnBomb(arc.x, arc.y, arc.Beats))
                {
                    ctx.Results.CreateDiffResult("Arc Head", Severity.Info, "Arc", "Arc head is not attached to a note", new(), new() { Anchor(arc, notes, arc.x, arc.y, arc.Beats) });
                }
                if (OnNote(notes, arc.tx, arc.ty, arc.TailInBeats) == null && !OnBomb(arc.tx, arc.ty, arc.TailInBeats))
                {
                    ctx.Results.CreateDiffResult("Arc Tail", Severity.Info, "Arc", "Arc tail is not attached to a note", new(), new() { Anchor(arc, notes, arc.tx, arc.ty, arc.TailInBeats) });
                }
            }
        }

        // Flag arc head and tail directions outside of 0 to 7
        public static void CheckDirection(CheckContext ctx, List<Arc> arcs, List<Note> notes)
        {
            foreach (var arc in arcs ?? new())
            {
                if (arc.CutDirection < 0 || arc.CutDirection > 7)
                {
                    ctx.Results.CreateDiffResult("Arc Head Direction", Severity.Info, "Arc", "Arc head direction should be set to a value from 0 to 7",
                        new() { new("CurrentDirection", arc.CutDirection.ToString()) }, new() { Anchor(arc, notes, arc.x, arc.y, arc.Beats) });
                }
                if (arc.TailCutDirection < 0 || arc.TailCutDirection > 7)
                {
                    ctx.Results.CreateDiffResult("Arc Tail Direction", Severity.Info, "Arc", "Arc tail direction should be set to a value from 0 to 7",
                        new() { new("CurrentDirection", arc.TailCutDirection.ToString()) }, new() { Anchor(arc, notes, arc.tx, arc.ty, arc.TailInBeats) });
                }
            }
        }

        // Flag arc heads and tails attached to a note of the other color
        public static void CheckColor(CheckContext ctx, List<Arc> arcs, List<Note> notes)
        {
            foreach (var arc in arcs ?? new())
            {
                var head = OnNote(notes, arc.x, arc.y, arc.Beats);
                if (head != null && head.Color != arc.Color)
                {
                    ctx.Results.CreateDiffResult("Arc Head Color", Severity.Info, "Arc", "Arc head is attached to a note of the other color", new(), new() { head });
                }
                var tail = OnNote(notes, arc.tx, arc.ty, arc.TailInBeats);
                if (tail != null && tail.Color != arc.Color)
                {
                    ctx.Results.CreateDiffResult("Arc Tail Color", Severity.Info, "Arc", "Arc tail is attached to a note of the other color", new(), new() { tail });
                }
            }
        }

        // Flag arc heads and tails turned more than 45 degrees away from the note they are attached to, with its angle offset
        // Dot notes and directions outside of 0 to 7 are skipped
        public static void CheckNoteDirection(CheckContext ctx, List<Arc> arcs, List<Note> notes)
        {
            bool IsDirection(int direction) => direction >= 0 && direction < Helper.DirectionToDegree.Length;
            void Compare(string name, string end, int direction, Note note)
            {
                if (note == null || !IsDirection(direction) || !IsDirection(note.CutDirection)) return;
                double noteAngle = Helper.DirectionToDegree[note.CutDirection] + note.AngleOffset;
                double difference = Math.Abs(Helper.Mod(Helper.DirectionToDegree[direction] - noteAngle + 180, 360) - 180);
                if (difference <= 45 + 0.001) return;
                ctx.Results.CreateDiffResult(name, Severity.Info, "Arc", $"Arc {end} direction should be within 45 degrees of the note direction",
                    new() { new("AngleDifference", Math.Round(difference, 2).ToString()) }, new() { note });
            }

            foreach (var arc in arcs ?? new())
            {
                Compare("Arc Head Note Direction", "head", arc.CutDirection, OnNote(notes, arc.x, arc.y, arc.Beats));
                Compare("Arc Tail Note Direction", "tail", arc.TailCutDirection, OnNote(notes, arc.tx, arc.ty, arc.TailInBeats));
            }
        }

        private static bool Same(BeatmapGridObject o, int x, int y, float beat) => o.x == x && o.y == y && Math.Abs(o.Beats - beat) < 0.001;

        private static Note OnNote(List<Note> notes, int x, int y, float beat) => notes.FirstOrDefault(n => Same(n, x, y, beat));

        // The note at the arc end, a placeholder note at its position otherwise
        private static Note Anchor(Arc arc, List<Note> notes, int x, int y, float beat) => OnNote(notes, x, y, beat) ?? new Note { Beats = beat, x = x, y = y, Color = arc.Color };
    }
}
