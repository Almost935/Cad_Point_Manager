using Cad_Point_Manager.Common;
using System;
using System.Globalization;
using System.IO;
using System.Windows;

namespace Cad_Point_Manager.Models.FontRendering
{
    public static class LffParser
    {
        public static StrokeFont Load(string filename)
        {
            StrokeFont font = new();
            StrokeGlyph? currentGlyph = null;

            foreach (string rawLine in File.ReadLines(filename))
            {
                string line = rawLine.Trim();
                if (line.Length == 0) continue;

                if (line.StartsWith('#'))
                {
                    ParseHeader(font, line);
                    continue;
                }

                if (line.StartsWith('['))
                {
                    currentGlyph = ParseGlyphHeader(font, line);
                    continue;
                }

                if (currentGlyph is null) continue;

                if (line.StartsWith('C') && IsCopyDirective(line))
                {
                    CopyGlyph(font, currentGlyph, line);
                    continue;
                }

                ParsePolyline(currentGlyph, line);
            }

            ComputeGlyphMetrics(font);
            return font;
        }

        private static bool IsCopyDirective(string line) =>
            line.Length > 1 && int.TryParse(line.AsSpan(1),
                NumberStyles.HexNumber, CultureInfo.InvariantCulture, out _);

        private static void ParseHeader(StrokeFont font, string line)
        {
            int colon = line.IndexOf(':');
            if (colon < 0) return;

            string key = line[1..colon].Trim();
            string value = line[(colon + 1)..].Trim();

            switch (key)
            {
                case "Name":
                    font.Name = value;
                    break;
                case "LetterSpacing":
                    font.LetterSpacing = double.Parse(value, CultureInfo.InvariantCulture);
                    break;
                case "WordSpacing":
                    font.WordSpacing = double.Parse(value, CultureInfo.InvariantCulture);
                    break;
            }
        }

        private static StrokeGlyph ParseGlyphHeader(StrokeFont font, string line)
        {
            int close = line.IndexOf(']');
            if (close < 0) throw new FormatException($"Invalid LFF glyph header: {line}");

            int codePoint = int.Parse(line.AsSpan(1, close - 1),
                NumberStyles.HexNumber, CultureInfo.InvariantCulture);

            StrokeGlyph glyph = new() { CodePoint = codePoint };
            font.Glyphs.Add(codePoint, glyph);
            return glyph;
        }

        private static void ParsePolyline(StrokeGlyph glyph, string line)
        {
            Vector2d? previousPoint = null;

            foreach (string token in line.Split(';'))
            {
                string[] parts = token.Trim().Split(',');
                if (parts.Length < 2) continue;

                Vector2d point = new(
                    double.Parse(parts[0], CultureInfo.InvariantCulture),
                    double.Parse(parts[1], CultureInfo.InvariantCulture));

                double bulge = 0;
                if (parts.Length >= 3 && parts[2].TrimStart().StartsWith('A'))
                {
                    bulge = double.Parse(parts[2].Trim()[1..], CultureInfo.InvariantCulture);
                }

                if (previousPoint.HasValue)
                    glyph.Lines.Add(new StrokeLine(previousPoint.Value, point, bulge));

                previousPoint = point;
            }
        }

        private static void CopyGlyph(StrokeFont font, StrokeGlyph target, string line)
        {
            int codePoint = int.Parse(line.AsSpan(1),
                NumberStyles.HexNumber, CultureInfo.InvariantCulture);

            if (!font.Glyphs.TryGetValue(codePoint, out var source))
                throw new FormatException($"LFF copied glyph U+{codePoint:X4} has not been parsed yet.");

            target.Lines.AddRange(source.Lines);
        }

        private static void ComputeGlyphMetrics(StrokeFont font)
        {
            foreach (StrokeGlyph glyph in font.Glyphs.Values)
            {
                Rect bounds = Rect.Empty;

                foreach (StrokeLine line in glyph.Lines)
                {
                    bounds.Union(new Point(line.Start.X, line.Start.Y));
                    bounds.Union(new Point(line.End.X, line.End.Y));
                }

                glyph.Bounds = bounds;
                if (!bounds.IsEmpty)
                    glyph.AdvanceWidth = bounds.Right + font.LetterSpacing;
            }

            if (font.Glyphs.TryGetValue((int)'I', out var capitalI) &&
                !capitalI.Bounds.IsEmpty)
            {
                font.DesignHeight = capitalI.Bounds.Height;
            }

            if (font.DesignHeight <= 0)
                throw new FormatException("Unable to determine LFF design height.");

            if (font.Glyphs.TryGetValue((int)' ', out var space))
                space.AdvanceWidth = font.WordSpacing;
        }
    }
}
