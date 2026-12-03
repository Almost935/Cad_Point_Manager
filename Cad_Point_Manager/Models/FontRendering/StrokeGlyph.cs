using SharpDX;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;

namespace Cad_Point_Manager.Models.FontRendering
{
    public sealed class StrokeGlyph
    {
        public int CodePoint { get; init; }
        public List<StrokeLine> Lines { get; } = [];
        public Rect Bounds { get; set; } = Rect.Empty;
        public double AdvanceWidth { get; set; }
    }
}
