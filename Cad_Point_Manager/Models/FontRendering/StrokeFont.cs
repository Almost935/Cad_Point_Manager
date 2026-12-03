
using SharpDX;
using System.Collections.Immutable;

namespace Cad_Point_Manager.Models.FontRendering
{
    public sealed class StrokeFont
    {
        public string Name { get; set; } = "";
        public double LetterSpacing { get; set; }
        public double WordSpacing { get; set; }
        public double DesignHeight { get; set; }
        public double Descender { get; set; }
        public bool IsShx { get; set; }

        public Dictionary<int, StrokeGlyph> Glyphs { get; } = [];
    }
}
