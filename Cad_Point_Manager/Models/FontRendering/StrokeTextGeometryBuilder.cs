
using System;
using System.Collections.Generic;
using Cad_Point_Manager.Common;
using Cad_Point_Manager.Helpers;

namespace Cad_Point_Manager.Models.FontRendering
{
    public static class StrokeTextGeometryBuilder
    {
        public static List<Vector2d> GetVertices(
            StrokeFont font,
            string? text,
            out double advanceWidth)
        {
            ArgumentNullException.ThrowIfNull(font);

            List<Vector2d> vertices = [];
            double penX = 0;

            foreach (var rune in (text ?? string.Empty).EnumerateRunes())
            {
                if (!font.Glyphs.TryGetValue(
                    rune.Value, out StrokeGlyph? glyph))
                {
                    penX += font.WordSpacing;
                    continue;
                }

                foreach (StrokeLine line in glyph.Lines)
                {
                    var points = MathHelpers.TessellateBulge(
                        line.Start,
                        line.End,
                        line.Bulge);

                    for (int i = 1; i < points.Count; i++)
                    {
                        vertices.Add(new Vector2d(
                            points[i - 1].X + penX,
                            points[i - 1].Y));

                        vertices.Add(new Vector2d(
                            points[i].X + penX,
                            points[i].Y));
                    }
                }

                penX += glyph.AdvanceWidth;
            }

            advanceWidth = penX;
            return vertices;
        }

        public static double MeasureAdvance(
            StrokeFont font,
            string? text)
        {
            ArgumentNullException.ThrowIfNull(font);

            double width = 0;

            foreach (var rune in (text ?? string.Empty).EnumerateRunes())
            {
                width += font.Glyphs.TryGetValue(
                    rune.Value, out StrokeGlyph? glyph)
                        ? glyph.AdvanceWidth
                        : font.WordSpacing;
            }

            return width;
        }
    }
}
