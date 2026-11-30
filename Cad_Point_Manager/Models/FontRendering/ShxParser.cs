using System.IO;

namespace Cad_Point_Manager.Models.FontRendering
{
    public static class ShxParser
    {
        public static StrokeFont Load(string filename)
        {
            using FileStream stream = File.OpenRead(filename);
            using BinaryReader reader = new(stream);

            // Identify the SHX file format.
            // Read font metadata and glyph records.
            // Decode SHX shape instructions into line segments.
            // Preserve each glyph's advance width.

            throw new NotImplementedException();
        }
    }
}
