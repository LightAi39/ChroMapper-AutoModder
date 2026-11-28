using BLMapCheck.BeatmapScanner.CriteriaCheck;
using BLMapCheck.Classes.Results;
using Parser.Map.Difficulty.V3.Base;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

namespace BLMapCheck.Classes.Helper
{
    internal class GenericMod
    {
        static public readonly string NumberPattern = @"^\d+([.,])?(\d+)?";
        static public readonly string NumberPattern2 = @"\d+([.,])?(\d+)?";
        // Leading delimiters, a sign in front of a number after the delimiters is kept (beat - +1/4, beat: -1/8, beat => +1/4)
        static public readonly string SpecialCharPattern = @"^[^\w]*?[^\w\s]\s*(?=[+-]\d)|^[^\w]+";
        private const float BeatTolerance = 0.002f;

        public static void Import(CheckContext ctx, string characteristic, string difficulty, int difficultyRank, List<string> mod)
        {
            ctx.SetDifficulty(characteristic, difficulty, difficultyRank);

            Severity severity;
            bool loop;
            bool keyword;
            float beat;
            int endIndex;
            string comment;
            string str;
            string substring;
            List<float> beats = new();

            DifficultyV3 current = ctx.Map.Difficulties.FirstOrDefault(x => x.Difficulty == difficulty && x.Characteristic == characteristic).Data;

            foreach (var line in mod)
            {
                str = line.Trim();
                keyword = false;
                comment = "";
                beats.Clear();

                // Compact-style format, lines without a prefix are Info
                severity = Severity.Info;
                var prefix = str.ToLowerInvariant();
                if (prefix.StartsWith("(x)"))
                {
                    severity = Severity.Error;
                    str = str.Remove(0, 3).Trim();
                }
                else if (prefix.StartsWith("(?)"))
                {
                    severity = Severity.Inconclusive;
                    str = str.Remove(0, 3).Trim();
                }
                else if (prefix.StartsWith("(s)"))
                {
                    severity = Severity.Suggestion;
                    str = str.Remove(0, 3).Trim();
                }
                else if (prefix.StartsWith("(i)") || prefix.StartsWith("(n)"))
                {
                    str = str.Remove(0, 3).Trim();
                }
                substring = str;
                // Search for first beat
                Match match = Regex.Match(str, NumberPattern2, RegexOptions.Compiled);
                if (match.Success)
                {
                    beat = TryParseFloat(match.Value);
                    if (beat >= 0)
                    {
                        do
                        {
                            loop = false;
                            beats.Add(beat);
                            endIndex = match.Index + match.Length;
                            substring = substring.Substring(endIndex).TrimStart(',', '.').Trim();

                            // If the word "and" is found, get the second number and end loop
                            if (substring.StartsWith("and"))
                            {
                                // Remove and and white space
                                substring = substring.Substring(3).Trim();
                                match = Regex.Match(substring, NumberPattern, RegexOptions.Compiled);
                                if (match.Success)
                                {
                                    keyword = true;
                                    beats.Add(TryParseFloat(match.Value));
                                    endIndex = match.Index + match.Length;
                                    substring = substring.Substring(endIndex).TrimStart(',', '.').Trim();
                                }
                            }
                            else
                            {
                                // Search for more beats on same line
                                match = Regex.Match(substring, NumberPattern, RegexOptions.Compiled);
                                if (match.Success)
                                {
                                    beat = TryParseFloat(match.Value);
                                    if (beat >= 0 && match.Index <= 2) loop = true;
                                }
                            }
                        } while (loop);

                        // Check for range
                        if (!keyword && substring.StartsWith("to"))
                        {
                            // Remove to and white space
                            string sub = substring.Substring(2).Trim();
                            // Write the whole thing on both beat
                            match = Regex.Match(sub, NumberPattern, RegexOptions.Compiled);
                            if (match.Success)
                            {
                                beats.Add(TryParseFloat(match.Value));
                                comment = str;
                            }
                            else comment = substring.Trim();
                        }
                        else if (!keyword && substring.StartsWith("-"))
                        {
                            // Remove - and white space
                            string sub = substring.Substring(1).Trim();

                            match = Regex.Match(sub, NumberPattern, RegexOptions.Compiled);
                            if (match.Success)
                            {
                                beat = TryParseFloat(match.Value);
                                // Verify that the next beat detected is further than the previous one
                                // Otherwise, probably just a delimiter
                                if (beat > beats.LastOrDefault())
                                {
                                    // Write the whole thing on both beat
                                    beats.Add(beat);
                                    comment = str;
                                }
                                else comment = substring.Trim();
                            }
                            else comment = substring.Trim();
                        }
                        else comment = substring.Trim();

                        // Remove special symbol and white space
                        comment = Regex.Replace(comment, SpecialCharPattern, "");

                        // BeatLeader difficulty compare format
                        if (line.StartsWith("- Removed"))
                        {
                            comment = comment.Insert(0, "Removed ");
                        }
                        else if (line.StartsWith("+ Added"))
                        {
                            comment = comment.Insert(0, "Added ");
                        }
                        else if (line.StartsWith("/ Modified"))
                        {
                            comment = comment.Insert(0, "Modified ");
                        }


                        foreach (var b in beats)
                        {
                            List<BeatmapObject> beatmapObject = new();
                            // Comments usually round the beat to a few decimals
                            bool AtBeat(BeatmapObject x) => Math.Abs(x.Beats - b) < BeatTolerance;
                            beatmapObject.AddRange(current.Notes.Where(AtBeat));
                            beatmapObject.AddRange(current.Bombs.Where(AtBeat));
                            beatmapObject.AddRange(current.Arcs.Where(AtBeat));
                            beatmapObject.AddRange(current.Chains.Where(AtBeat));
                            beatmapObject.AddRange(current.Walls.Where(AtBeat));
                            // Create a fake object if necessary, otherwise there won't be any comment
                            if (beatmapObject.Count == 0)
                            {
                                Parser.Map.Difficulty.V3.Grid.Note obj = new()
                                {
                                    Beats = b,
                                    x = 0,
                                    y = 0,
                                    Color = 0
                                };
                                beatmapObject.Add(obj);
                            }

                            ctx.Results.CreateDiffResult("Mod", severity, "Mod", comment, new(), beatmapObject);
                        }
                    }
                }
            }

        }

        private static readonly CultureInfo frenchCulture = new("fr-FR");

        public static float TryParseFloat(string line)
        {

            if (float.TryParse(line, NumberStyles.Float, frenchCulture, out float result))
            {
                return result;
            }
            else if (float.TryParse(line, NumberStyles.Float, CultureInfo.InvariantCulture, out result))
            {
                return result;
            }
            else
            {
                string periodSeparatedNumber = line.Replace(',', '.');
                if (float.TryParse(periodSeparatedNumber, NumberStyles.Float, CultureInfo.InvariantCulture, out result))
                {
                    return result;
                }
                else
                {
                    return -1;
                }
            }
        }
    }
}
