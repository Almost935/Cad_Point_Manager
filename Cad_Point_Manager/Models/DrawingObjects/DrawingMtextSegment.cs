using Cad_Point_Manager.Common;
using Cad_Point_Manager.Controls.D3DControl;
using Cad_Point_Manager.Controls.D3DControl.Rendering.Helpers;
using Cad_Point_Manager.Controls.D3DControl.Rendering.Msdf;
using Cad_Point_Manager.Extensions;
using Cad_Point_Manager.Helpers;
using Cad_Point_Manager.Models.DrawingObjects.HelperClasses;
using Cad_Point_Manager.Models.FontRendering;
using Cad_Point_Manager.Services.Exporting;
using PdfSharpCore.Drawing;
using SharpDX;
using SharpDX.DirectWrite;
using SharpDX.Mathematics.Interop;
using System.Diagnostics;
using System.Windows;

using FontStretch = SharpDX.DirectWrite.FontStretch;
using FontStyle = SharpDX.DirectWrite.FontStyle;
using FontWeight = SharpDX.DirectWrite.FontWeight;
using Point = System.Windows.Point;
using MTextAlignment = Cad_Point_Manager.Common.MTextAlignment;

namespace Cad_Point_Manager.Models.DrawingObjects
{
    public class DrawingMtextSegment : DrawingText, IDisposable
    {
        #region Fields
        private TextFormat _textFormat = null;
        private FontFace _fontFace = null;
        #endregion

        #region Properties
        public DrawingMtext DrawingMtext { get; set; }
        public string FontFamilyName { get; set; }
        public TextLayout TextLayout { get; set; }
        public bool IsItalic { get; set; } = false;
        public bool IsBold { get; set; } = false;
        public bool IsNewLine { get; set; } = false;
        public MTextAlignment TextAlignment { get; set; }
        public double SpaceWidth { get; set; }
        public double XOffset { get; set; } = 0;
        public double YOffset { get; set; } = 0;
        public double GlowOffset { get; set; }
        public double FontSizeFactor { get; set; } = 1;
        public double AdvanceWidth { get; set; }
        public LffFont LffFont { get; set; }
        #endregion

        #region Constructors
        public DrawingMtextSegment(DrawingMtext drawingMtext, ObjectLayer layer, string text, Vector4 objectColor, ColorType colorType,
            LineType lineType, Vector2d position, double rotation, double fontHeight, string fontFamilyName, bool isItalic, bool isBold,
            bool isUnderlined, bool isStrikeOut, bool isOverStrike, bool isNewLine, double maxWidth, TextRenderStyle textRenderStyle,
            MTextAlignment textAlignment = MTextAlignment.Left, bool isPartOfBlock = false, DrawingBlock block = null)
        {
            Type = DrawingObjectType.DrawingMtextSegment;
            DrawingMtext = drawingMtext;
            Layer = layer;
            EntityObject = drawingMtext.EntityObject;
            Text = text;
            ObjectColor = objectColor;
            ColorType = colorType;
            LineType = lineType;
            Position = position;
            Rotation = rotation;
            TextHeight = fontHeight;
            FontFamilyName = fontFamilyName;
            IsItalic = isItalic;
            IsBold = isBold;
            IsUnderlined = isUnderlined;
            IsStrikeOut = isStrikeOut;
            IsOverStrike = isOverStrike;
            IsNewLine = isNewLine;
            MaxWidth = maxWidth;
            TextRenderStyle = textRenderStyle;
            IsPartOfBlock = isPartOfBlock;
            TextAlignment = textAlignment;
            DrawingBlock = block;
            GlowOffset = TextHeight * GlobalHelperProperties.TextHeightToGlowOffsetFactor;

            UpdateColor();
        }
        #endregion

        #region Methods
        public override void UpdateData() { }

        public override void DrawToPdf(PdfRenderContext context, XPen pen)
        {
            var fontFamily = PdfDrawingHelpers.GetFontFamily(FontFamilyName);

            XFontStyle style = XFontStyle.Regular;
            if (IsBold) { style |= XFontStyle.Bold; }
            if (IsItalic) { style |= XFontStyle.Italic; }

            var fontSizePts = TextHeight * FontSizeFactor * context.WorldToPdf.M11;
            var font = new XFont(fontFamily, fontSizePts, style);
            var brush = new XSolidBrush(PdfTransform.ToXColor(GetColor().ToVector4()));

            var pPdf = PdfDrawingHelpers.WorldToPdf(Position, context.WorldToPdf);
            var size = context.Graphics.MeasureString(Text, font);

            double x = pPdf.X;
            double y = pPdf.Y;

            if (TextRenderStyle == TextRenderStyle.Stroke)
            {
                foreach (var line in LineInstances)
                {
                    Vector2d start = new(
                        line.Start.X + context.RenderOrigin.X,
                        line.Start.Y + context.RenderOrigin.Y);
                    Vector2d end = new(
                        line.End.X + context.RenderOrigin.X,
                        line.End.Y + context.RenderOrigin.Y);

                    XPoint p1 = PdfTransform.WorldToPdf(
                        start, context.WorldToPdf);
                    XPoint p2 = PdfTransform.WorldToPdf(
                        end, context.WorldToPdf);

                    context.Graphics.DrawLine(pen, p1, p2);
                }
            }
            else
            {
                context.Graphics.DrawString(Text, font, brush, new XPoint(x, y));
            }

            if (IsUnderlined || IsStrikeOut || IsOverStrike)
            {
                var linePen = new XPen(brush.Color, fontSizePts * 0.01);

                var m = font.Metrics;
                double em = m.UnitsPerEm;

                double ascentPt = fontSizePts * (m.Ascent / em);
                double descentPt = fontSizePts * (m.Descent / em);
                double baselineY = y;

                double underlineY = baselineY + descentPt * 0.95;
                double strikeY = baselineY - ascentPt * 0.35;
                double overstrikeY = baselineY - ascentPt * 0.95;

                if (IsUnderlined)
                {
                    context.Graphics.DrawLine(linePen, x, underlineY, x + size.Width, underlineY);
                }
                if (IsStrikeOut)
                {
                    context.Graphics.DrawLine(linePen, x, strikeY, x + size.Width, strikeY);
                }
                if (IsOverStrike)
                {
                    context.Graphics.DrawLine(linePen, x, overstrikeY, x + size.Width, overstrikeY);
                }
            }
        }

        public override void MouseEnter()
        {
            this.IsMouseOver = true;
        }
        public override void MouseLeave()
        {
            this.IsMouseOver = false;
        }

        public override void Select()
        {
            this.IsSelected = true;
        }
        public override void Deselect()
        {
            this.IsSelected = false;
        }

        public override double DistanceToPoint(Vector2d p, MsdfAtlas atlas = null)
        {
            return double.MaxValue;
        }
        public override void UpdateBounds()
        {
            //if (TextRenderStyle == TextRenderStyle.Stroke)
            //{
            //    if (LineInstances.Count == 0)
            //    {
            //        Bounds = Rect.Empty;
            //        return;
            //    }

            //    float minX = Math.Min(LineInstances.Min(v => v.Start.X), LineInstances.Min(v => v.End.X));
            //    float maxX = Math.Max(LineInstances.Max(v => v.Start.X), LineInstances.Max(v => v.End.X));
            //    float minY = Math.Min(LineInstances.Min(v => v.Start.Y), LineInstances.Min(v => v.End.Y));
            //    float maxY = Math.Max(LineInstances.Max(v => v.Start.Y), LineInstances.Max(v => v.End.Y));

            //    Bounds = new Rect(minX, minY, maxX - minX, maxY - minY);
            //}
            //else
            //{
            //    Bounds = Rect.Empty;

            //    foreach (var vertex in TextVertices)
            //    {
            //        Bounds.Union((System.Windows.Point)vertex);
            //    }
            //}
        }
        public Rect GetMtextBounds(Vector2d renderOrigin)
        {
            Bounds = GetGeometryBounds(renderOrigin);
            return Bounds;
        }

        public void GetTextLayout(Factory1 factory)
        {
            FontWeight fontWeight;
            if (IsBold) { fontWeight = FontWeight.Bold; } else { fontWeight = FontWeight.Normal; }

            FontStyle fontStyle;
            if (IsItalic) { fontStyle = FontStyle.Italic; } else { fontStyle = FontStyle.Normal; }

            _textFormat = new(factory, FontFamilyName, fontWeight, fontStyle, (float)TextHeight);
            TextLayout = new(factory, Text, _textFormat, float.MaxValue, float.MaxValue, 96, true);

            SpaceWidth = TextRenderingHelpers.GetSpaceWidth(factory, FontFamilyName, (float)TextHeight);
        }

        public override void UpdateVertices(
            ResCache resCache, uint layerId, uint lineTypeId, SceneIdMap sceneIdMap,
            D3dStateBuffers stateBuffers, Vector2d renderOrigin)
        {
            var objectId = sceneIdMap.GetOrAddObjectId(this, out var isNewObj);
            if (isNewObj) { stateBuffers.InitializeObjectState(sceneIdMap.MaxObjectId, this, objectId); }

            if (TextRenderStyle == TextRenderStyle.Stroke)
            {
                List<Vector2d> vertices = GetLffVertices();
                LineInstances = GetLineVertices(vertices, layerId, objectId, renderOrigin);
                GetMtextBounds(renderOrigin);
                SpaceWidth = LffFont.WordSpacing * TextHeightScaleFactor;

                if (LffFont.IsShx)
                {
                    AdvanceWidth = GetShxAdvanceWidth();
                }
                else
                {
                    AdvanceWidth = SpaceWidth + Bounds.Width;
                }

                TextVertices = [];
            }
            else
            {
                GetTextLayout(resCache.WriteFactory);
                UpdateFontFace(resCache);
                FontSizeFactor = TextRenderingHelpers.GetFontSizeFactor(resCache, TextLayout, _fontFace);
                AdvanceWidth = TextLayout.Metrics.WidthIncludingTrailingWhitespace * FontSizeFactor;

                (List<Vector2d> vertices, RawRectangleF bounds) =
                    TextRenderingHelpers.TesselateTextLayout(resCache, TextLayout, Text, _fontFace);

                TextVertices = GetTextVertices(vertices, layerId, objectId, renderOrigin);

                GetMtextBounds(renderOrigin);

                LineInstances = [];
            }
        }

        private List<TextVertex> GetTextVertices(
            List<Vector2d> vertices, uint layerId, uint objectId, Vector2d renderOrigin)
        {
            List<TextVertex> textVertices = [];

            for (int i = 0; i < vertices.Count; i += 3)
            {
                var v1 = vertices[i];
                var v2 = vertices[i + 1];
                var v3 = vertices[i + 2];

                TextVertex textVertex1 = new(v1.ToGpuRelative(renderOrigin), layerId, objectId);
                TextVertex textVertex2 = new(v2.ToGpuRelative(renderOrigin), layerId, objectId);
                TextVertex textVertex3 = new(v3.ToGpuRelative(renderOrigin), layerId, objectId);

                textVertices.AddRange([textVertex1, textVertex2, textVertex3]);
            }

            return textVertices;
        }
        private List<LineInstance> GetLineVertices(List<Vector2d> vertices, uint layerId, uint objectId, Vector2d renderOrigin)
        {
            List<LineInstance> lineInstances = [];

            if (TextRenderStyle == TextRenderStyle.Triangle) { return lineInstances; }

            if (LffFont is null)
            {
                throw new Exception("LffFont is null.");
            }

            TextHeightScaleFactor = TextHeight / LffFont.DesignHeight;

            var transform = UnrotatedTransform;
            double accumulatedDistance = 0.0;

            for (int i = 0; i < vertices.Count; i += 2)
            {
                LineInstanceFlags flags = LineInstanceFlags.None;

                if (i == 0)
                    flags |= LineInstanceFlags.ForceStartVisible;

                if (i == vertices.Count - 2)
                    flags |= LineInstanceFlags.ForceEndVisible;

                var v1 = vertices[i];
                var v2 = vertices[i + 1];
                var scaledVector1 = Vector2d.TransformCoordinate(v1, transform);
                var scaledVector2 = Vector2d.TransformCoordinate(v2, transform);

                LineInstance lineInstance = new(
                    scaledVector1.ToGpuRelative(renderOrigin), scaledVector2.ToGpuRelative(renderOrigin),
                    layerId, objectId, (float)accumulatedDistance, (uint)flags, 0);

                lineInstances.Add(lineInstance);

                double segmentLength = Vector2d.Distance(scaledVector1, scaledVector2);
                accumulatedDistance += segmentLength;
            }

            return lineInstances;
        }

        public void ApplyTranslate(Vector2d rowTransform)
        {
            Vector2d transform = new(rowTransform.X + XOffset, rowTransform.Y);
            Translate(transform);
        }
        private void Translate(Vector2d offset)
        {
            Position += offset;

            for (int i = 0; i < TextVertices.Count; i++)
            {
                TextVertices[i] = TextVertices[i].Translate(offset.ToSharpDXVector2());
            }
            for (int i = 0; i < LineInstances.Count; i++)
            {
                LineInstances[i] = LineInstances[i].Translate(offset.ToSharpDXVector2());
            }
        }

        private void UpdateFontFace(ResCache resCache)
        {
            FontWeight fontWeight = IsBold ? FontWeight.Bold : FontWeight.Normal;
            FontStyle fontStyle = IsItalic ? FontStyle.Italic : FontStyle.Normal;
            _fontFace = resCache.GetFontFace(FontFamilyName, fontWeight, FontStretch.Normal, fontStyle);
        }

        private List<Vector2d> GetLffVertices()
        {
            LffFont = LffFontManager.GetFont(FontFamilyName);

            if (LffFont == null)
            {
                throw new Exception($"Font '{FontFamilyName}' not found in LffFontManager.");
            }

            List<Vector2d> vertices = [];
            double penX = 0;

            foreach (char c in Text)
            {
                if (!LffFont.Glyphs.TryGetValue(c, out var glyph))
                {
                    penX += LffFont.WordSpacing;
                    continue;
                }

                foreach (var stroke in glyph.Strokes)
                {
                    foreach (var segment in stroke.Segments)
                    {
                        var pts = MathHelpers.TessellateBulge(segment.Start, segment.End, segment.Bulge);

                        for (int i = 1; i < pts.Count; i++)
                        {
                            vertices.Add(new Vector2d(pts[i - 1].X + penX, pts[i - 1].Y));
                            vertices.Add(new Vector2d(pts[i].X + penX, pts[i].Y));
                        }
                    }
                }

                penX += glyph.AdvanceWidth;
            }

            return vertices;
        }

        public void GenerateDecorations(
            uint layerId, uint objectId, Vector2d renderOrigin)
        {
            if (!IsUnderlined && !IsOverStrike && !IsStrikeOut)
                return;

            AddTextDecorations(
                Position.X,
                Position.Y,
                AdvanceWidth,
                TextHeight,
                IsUnderlined,
                IsOverStrike,
                IsStrikeOut,
                layerId,
                objectId,
                renderOrigin);
        }

        private double GetShxAdvanceWidth()
        {
            double width = 0;

            foreach (char c in Text)
            {
                if (LffFont.Glyphs.TryGetValue(c, out var glyph))
                {
                    width += glyph.AdvanceWidth;
                }
                else
                {
                    width += LffFont.WordSpacing;
                }
            }

            return width * TextHeightScaleFactor * TextWidthScaleFactor;
        }
        #endregion

        #region IDisposable Support
        private bool disposedValue = false;

        protected virtual void Dispose(bool disposing)
        {
            if (!disposedValue)
            {
                if (disposing)
                {
                    _textFormat?.Dispose();
                    _textFormat = null;
                    TextLayout?.Dispose();
                    TextLayout = null;
                }
                disposedValue = true;
            }
        }

        public void Dispose()
        {
            Dispose(true);
        }
        #endregion
    }
}
