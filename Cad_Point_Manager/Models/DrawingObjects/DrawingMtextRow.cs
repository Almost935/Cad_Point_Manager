using Cad_Point_Manager.Common;
using DocumentFormat.OpenXml.Drawing;
using SharpDX;
using System.Diagnostics;

namespace Cad_Point_Manager.Models.DrawingObjects
{
    public class DrawingMtextRow : IDisposable
    {
        #region Fields
        private List<DrawingMtextSegment> _segments = [];
        #endregion

        #region Properties
        public double Height { get; set; } = 0;
        public double MaxWidth { get; set; }
        public MTextAlignment TextAlignment { get; set; }
        public Vector2d BaseRowPosition { get; set; } = Vector2d.Zero;

        public List<DrawingMtextSegment> Segments => _segments;
        public double Width =>
            Segments.Sum(s =>
                s.StrokeFont?.IsShx == true
                    ? s.AdvanceWidth
                    : s.Bounds.Width)
            +
            Segments.Skip(1)
                .Where(s => s.StrokeFont?.IsShx != true)
                .Sum(s => s.SpaceWidth);

        public Vector2d CurrentTranslate { get; private set; } = Vector2d.Zero;
        public Vector2d OverallTranslate { get; private set; } = Vector2d.Zero;
        #endregion

        #region Constructors
        public DrawingMtextRow(List<DrawingMtextSegment> segments, Vector2d basePosition, double maxWidth)
        {
            _segments = segments;
            TextAlignment = _segments.First().TextAlignment;
            BaseRowPosition = basePosition;
            MaxWidth = maxWidth;
        }
        #endregion

        #region Methods
        public void UpdateBounds()
        {
            foreach (var segment in Segments)
            {
                segment.UpdateBounds();
            }
        }
        public void AddSegment(DrawingMtextSegment segment)
        {
            Segments.Add(segment);
            double rowHeight = segment.TextHeight;

            if (rowHeight > Height) { Height = rowHeight; }
        }
        public void ClearSegments()
        {
            Segments.ForEach(s => s.Dispose());
            Segments.Clear();
            Height = 0;
        }

        public void GetHeight()
        {
            for (int i = 0; i < Segments.Count; i++)
            {
                var segment = Segments[i];
                double rowHeight = segment.TextHeight;

                if (rowHeight > Height) { Height = rowHeight; }
            }
        }
        public void SetTextSegmentsXOffset()
        {
            DrawingMtextSegment prevSegment = null;
            double currentXOffset = 0;
            for (int i = 0; i < Segments.Count; i++)
            {
                var segment = Segments[i];

                var prevAdvanceWidth = prevSegment?.AdvanceWidth ?? 0;
                currentXOffset += prevAdvanceWidth;

                segment.XOffset = currentXOffset;
                prevSegment = segment;
            }
        }

        public void UpdateTranslate(Vector2d offset)
        {
            CurrentTranslate += offset;
            OverallTranslate += offset;
        }
        public void ApplyTranslate()
        {
            foreach (var segment in Segments)
            {
                segment.ApplyTranslate(CurrentTranslate);
            }
            CurrentTranslate = Vector2d.Zero; // Reset current translate after applying to segments
        }
        #endregion

        #region IDisposable Support
        private bool disposedValue = false; // To detect redundant calls

        protected virtual void Dispose(bool disposing)
        {
            if (!disposedValue)
            {
                if (disposing)
                {
                    Segments.ForEach(s => s.Dispose());
                    Segments.Clear();
                }
                disposedValue = true;
            }
        }

        // Override a finalizer only if Dispose(bool disposing) above has code to free unmanaged resources.
        ~DrawingMtextRow()
        {
            // Do not change this code. Put cleanup code in Dispose(bool disposing) above.
            Dispose(false);
        }

        // This code added to correctly implement the disposable pattern.
        public void Dispose()
        {
            // Do not change this code. Put cleanup code in Dispose(bool disposing) above.
            Dispose(true);
            // Uncomment the following line if the finalizer is overridden above.
            // GC.SuppressFinalize(this);
        }
        #endregion
    }
}
