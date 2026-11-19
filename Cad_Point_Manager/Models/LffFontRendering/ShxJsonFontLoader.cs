using Cad_Point_Manager.Common;
using SharpDX;
using System;
using System.Globalization;
using System.IO;
using System.Text.Json;

namespace Cad_Point_Manager.Models.LffFontRendering
{
    /// <summary>
    /// Loads stroke geometry extracted from an SHX file into the existing
    /// LffFont/LffGlyph/LffStroke model. No LFF parsing or SHX runtime parser required.
    /// </summary>
    public static class ShxJsonFontLoader
    {
        public static LffFont Load(string path)
        {
            using var document = JsonDocument.Parse(File.ReadAllText(path));
            var root = document.RootElement;

            var font = new LffFont
            {
                Name = root.GetProperty("name").GetString() ?? "SHX",
                DesignHeight = (float)root.GetProperty("capHeight").GetDouble(),
                IsShx = true
            };

            if (font.DesignHeight <= 0)
                throw new FormatException("SHX capHeight must be positive.");

            foreach (var entry in root.GetProperty("glyphs").EnumerateObject())
            {
                int codepoint = int.Parse(entry.Name, CultureInfo.InvariantCulture);
                if (codepoint < char.MinValue || codepoint > char.MaxValue)
                    continue; // Existing LffFont indexes glyphs by UTF-16 char.

                var element = entry.Value;
                var glyph = new LffGlyph
                {
                    Character = (char)codepoint,
                    AdvanceWidth = (float)element.GetProperty("advance").GetDouble()
                };

                bool hasGeometry = false;
                double minX = double.PositiveInfinity, minY = double.PositiveInfinity;
                double maxX = double.NegativeInfinity, maxY = double.NegativeInfinity;

                foreach (var segmentArray in element.GetProperty("segments").EnumerateArray())
                {
                    if (segmentArray.GetArrayLength() != 4)
                        throw new FormatException($"Invalid stroke for glyph {codepoint}.");

                    var start = new Vector2d(segmentArray[0].GetDouble(), segmentArray[1].GetDouble());
                    var end = new Vector2d(segmentArray[2].GetDouble(), segmentArray[3].GetDouble());

                    var stroke = new LffStroke();
                    stroke.Segments.Add(new LffPathSegment { Start = start, End = end, Bulge = 0 });
                    glyph.Strokes.Add(stroke);

                    minX = Math.Min(minX, Math.Min(start.X, end.X));
                    minY = Math.Min(minY, Math.Min(start.Y, end.Y));
                    maxX = Math.Max(maxX, Math.Max(start.X, end.X));
                    maxY = Math.Max(maxY, Math.Max(start.Y, end.Y));
                    hasGeometry = true;
                }

                if (hasGeometry)
                    glyph.Bounds = new RectangleF((float)minX, (float)minY,
                        (float)(maxX - minX), (float)(maxY - minY));

                font.Glyphs[glyph.Character] = glyph;
            }

            font.WordSpacing = font.Glyphs.TryGetValue(' ', out var space)
                ? space.AdvanceWidth : 0;
            font.LetterSpacing = 0; // Already included in extracted SHX advances.
            return font;
        }
    }
}
