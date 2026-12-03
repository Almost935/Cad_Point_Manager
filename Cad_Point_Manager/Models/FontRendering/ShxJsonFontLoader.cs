using Cad_Point_Manager.Common;
using System;
using System.Globalization;
using System.IO;
using System.Text.Json;
using System.Windows;

namespace Cad_Point_Manager.Models.FontRendering
{
    public static class ShxJsonFontLoader
    {
        public static StrokeFont Load(string path)
        {
            using JsonDocument document = JsonDocument.Parse(File.ReadAllText(path));
            JsonElement root = document.RootElement;

            StrokeFont font = new()
            {
                Name = root.GetProperty("name").GetString() ?? "SHX",
                DesignHeight = root.GetProperty("capHeight").GetDouble(),
                Descender = root.TryGetProperty("descender", out var d) ? d.GetDouble() : 0,
                IsShx = true,
                LetterSpacing = 0 // Included in source glyph advances.
            };

            if (font.DesignHeight <= 0)
                throw new FormatException("SHX capHeight must be positive.");

            foreach (JsonProperty entry in root.GetProperty("glyphs").EnumerateObject())
            {
                int codePoint = int.Parse(entry.Name, CultureInfo.InvariantCulture);
                if (codePoint < 0 || codePoint > 0x10FFFF ||
                    codePoint is >= 0xD800 and <= 0xDFFF)
                    continue;

                JsonElement element = entry.Value;
                StrokeGlyph glyph = new()
                {
                    CodePoint = codePoint,
                    AdvanceWidth = element.GetProperty("advance").GetDouble()
                };

                Rect bounds = Rect.Empty;
                foreach (JsonElement segment in element.GetProperty("segments").EnumerateArray())
                {
                    if (segment.GetArrayLength() != 4)
                        throw new FormatException($"Invalid stroke for glyph U+{codePoint:X}.");

                    Vector2d start = new(segment[0].GetDouble(), segment[1].GetDouble());
                    Vector2d end = new(segment[2].GetDouble(), segment[3].GetDouble());

                    glyph.Lines.Add(new StrokeLine(start, end));
                    bounds.Union(new Point(start.X, start.Y));
                    bounds.Union(new Point(end.X, end.Y));
                }

                glyph.Bounds = bounds;
                font.Glyphs[codePoint] = glyph;
            }

            font.WordSpacing = font.Glyphs.TryGetValue((int)' ', out var space)
                ? space.AdvanceWidth : 0;
            return font;
        }
    }
}
