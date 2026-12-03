using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cad_Point_Manager.Models.FontRendering
{
    public static class CadFontManager
    {
        private static readonly Dictionary<string, StrokeFont> _cache = new();

        public static StrokeFont GetFont(string filename)
        {
            filename = filename.ToLowerInvariant();

            if (_cache.TryGetValue(filename, out var font))
                return font;

            if (filename.EndsWith(".shx", StringComparison.OrdinalIgnoreCase))
            {
                string jsonFilename =
                    Path.GetFileNameWithoutExtension(filename) + ".strokes.json";

                string jsonPath = Path.Combine(
                    AppDomain.CurrentDomain.BaseDirectory,
                    "Resources",
                    "ShxFonts",
                    jsonFilename);

                if (!File.Exists(jsonPath))
                {
                    throw new FileNotFoundException(
                        $"Unable to locate SHX font data: {jsonPath}");
                }

                font = ShxJsonFontLoader.Load(jsonPath);
            }
            else
            {
                string path = Path.Combine(
                    AppDomain.CurrentDomain.BaseDirectory,
                    "Resources",
                    "LffFonts",
                    filename);

                if (!File.Exists(path))
                {
                    throw new FileNotFoundException(
                        $"Unable to locate LFF font: {path}");
                }

                font = LffParser.Load(path);
            }

            _cache[filename] = font;

            return font;
        }
    }
}
