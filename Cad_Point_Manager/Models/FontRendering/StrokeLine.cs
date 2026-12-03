using Cad_Point_Manager.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cad_Point_Manager.Models.FontRendering
{
    public readonly record struct StrokeLine(
        Vector2d Start,
        Vector2d End,
        double Bulge = 0);
}
