using Cad_Point_Manager.Common;
using Cad_Point_Manager.Extensions;
using Cad_Point_Manager.Helpers;
using DocumentFormat.OpenXml.Drawing;
using netDxf.Entities;
using SharpDX;
using System.Diagnostics;
using Point = System.Windows.Point;
using MTextAlignment = Cad_Point_Manager.Common.MTextAlignment;

namespace Cad_Point_Manager.Models.DrawingObjects
{
    public class DrawingMtextBlock : IDisposable
    {
        #region Fields
        private const float _mtextLineSpacingFactor = 0.15f;

        private readonly List<DrawingMtextRow> _rows = [];
        #endregion

        #region Properties
        public List<DrawingMtextRow> Rows => _rows;
        public double Height { get; set; } = 0;
        public double Width => _rows.Max(row => row.Width);
        public double MaxWidth { get; set; }
        public Vector2d BasePosition { get; set; } = Vector2d.Zero;
        public double Rotation { get; set; } = 0;
        public int NumberOfRows => Rows.Count;
        public TextBox TextBox { get; set; } = TextBox.Empty;
        public MTextAttachment AttachmentPoint { get; set; }
        public Vector2d AttachmentOffset { get; set; } = Vector2d.Zero; // This will be used to offset the attachment point from the base position
        public bool AllowsWrapping { get; set; } // This can be used to determine whether to allow text wrapping when adding segments
        #endregion

        #region Constructors
        public DrawingMtextBlock(
            double maxWidth, Vector2d basePosition, MTextAttachmentPoint attachmentPoint,
            double rotation, bool allowsWrapping)
        {
            MaxWidth = maxWidth;
            BasePosition = basePosition;
            AttachmentPoint = TextRenderingHelpers.GetMtextAttachmentPoint(attachmentPoint);
            Rotation = rotation;
            AllowsWrapping = allowsWrapping;
        }
        #endregion

        #region Methods
        public void AddRow(DrawingMtextRow row)
        {
            _rows.Add(row);
        }
        public bool RemoveRow(DrawingMtextRow row)
        {
            return _rows.Remove(row);
        }
        public void ClearRows()
        {
            _rows.ForEach(row => row.Dispose());
            _rows.Clear();
            Height = 0;
            AttachmentOffset = Vector2d.Zero;
        }

        public void SetTextPositions()
        {
            if (_rows.Count == 0) { return; } // No rows to set positions for

            SetRowBasePositions(); // Set the base positions for each 
            SetRowYOffsets(); // Calculate the Y offsets for each row based on line spacing
            SetRowXOffsets(); // Calculate the X offsets for each segment in the rows
            GetTextBox(Height);
            SetTextAttachmentOffsets(TextBox);

            foreach (var row in _rows)
            {
                row.ApplyTranslate(); // Apply the translation to each row's segments based on the current offsets
                row.UpdateBounds(); // Update the bounds of each row after translation
            }
        }

        public void SetTextAttachmentOffsets(TextBox textBox)
        {
            if (NumberOfRows > 0)
            {
                double firstRowHeight = _rows.First().Height; // Get the height of the first row to use as a reference for the attachment point calculation
                double width = textBox.Width; // Get the width of the textbox to use for alignment calculations

                switch (AttachmentPoint)
                {
                    case Common.MTextAttachment.TopLeft:
                        {
                            AttachmentOffset = new(0, -firstRowHeight);
                            break;
                        }
                    case Common.MTextAttachment.TopCenter:
                        {
                            AttachmentOffset = new(-width / 2, -firstRowHeight);
                            break;
                        }
                    case Common.MTextAttachment.TopRight:
                        {
                            AttachmentOffset = new(-width, -firstRowHeight);
                            break;
                        }
                    case Common.MTextAttachment.MiddleLeft:
                        {
                            if (_rows.Count > 1)
                            {
                                AttachmentOffset = new(0, firstRowHeight / 2);  // For multiple rows, align to the middle of the first row instead of the top
                            }
                            else
                            {
                                AttachmentOffset = new(0, -firstRowHeight / 2); // For single row, keep it centered vertically
                            }
                            break;
                        }
                    case Common.MTextAttachment.MiddleCenter:
                        {
                            if (_rows.Count > 1)
                            {
                                AttachmentOffset = new(-width / 2, firstRowHeight / 2);  // For multiple rows, align to the middle of the first row instead of the top
                            }
                            else
                            {
                                AttachmentOffset = new(-width / 2, -firstRowHeight / 2); // For single row, keep it centered vertically
                            }
                            break;
                        }
                    case Common.MTextAttachment.MiddleRight:
                        {
                            if (_rows.Count > 1)
                            {
                                AttachmentOffset = new(-width, firstRowHeight / 2);  // For multiple rows, align to the middle of the first row instead of the top
                            }
                            else
                            {
                                AttachmentOffset = new(-width, -firstRowHeight / 2); // For single row, keep it centered vertically
                            }
                            break;
                        }
                    case Common.MTextAttachment.BottomLeft:
                        {
                            if (_rows.Count > 1)
                            {
                                AttachmentOffset = new(0, firstRowHeight * 2);  // For multiple rows, align to the middle of the first row instead of the top
                            }
                            else
                            {
                                AttachmentOffset = new(0, 0); // For single row, keep it centered vertically
                            }
                            break;
                        }
                    case Common.MTextAttachment.BottomCenter:
                        {
                            if (_rows.Count > 1)
                            {
                                AttachmentOffset = new(-width / 2, firstRowHeight * 2);  // For multiple rows, align to the middle of the first row instead of the top
                            }
                            else
                            {
                                AttachmentOffset = new(-width / 2, 0); // For single row, keep it centered vertically
                            }
                            break;
                        }
                    case Common.MTextAttachment.BottomRight:
                        {
                            if (_rows.Count > 1)
                            {
                                AttachmentOffset = new(-width, firstRowHeight * 2);  // For multiple rows, align to the middle of the first row instead of the top
                            }
                            else
                            {
                                AttachmentOffset = new(-width, 0); // For single row, keep it centered vertically
                            }
                            break;
                        }
                    default:
                        break;
                }

                foreach (var row in _rows)
                {
                    if (row.TextAlignment == MTextAlignment.Right)
                    {
                        row.UpdateTranslate(new Vector2d((TextBox.Width - row.Width), 0));
                    }
                    if (row.TextAlignment == MTextAlignment.Center)
                    {
                        row.UpdateTranslate(new Vector2d((TextBox.Width - row.Width) / 2, 0));
                    }
                    row.UpdateTranslate(AttachmentOffset);
                }
            }
        }
        public void GetTextBox(double textBoxHeight)
        {
            switch (AttachmentPoint)
            {
                case Common.MTextAttachment.TopLeft:
                    TextBox = new TextBox(
                        BasePosition,
                        BasePosition,
                        new Vector2d(BasePosition.X + MaxWidth, BasePosition.Y - textBoxHeight));
                    break;

                case Common.MTextAttachment.TopCenter:
                    TextBox = new TextBox(
                        BasePosition,
                        new Vector2d(BasePosition.X - MaxWidth * 0.5f, BasePosition.Y),
                        new Vector2d(BasePosition.X + MaxWidth * 0.5f, BasePosition.Y - textBoxHeight));
                    break;

                case Common.MTextAttachment.TopRight:
                    TextBox = new TextBox(
                        BasePosition,
                        new Vector2d(BasePosition.X - MaxWidth, BasePosition.Y),
                        new Vector2d(BasePosition.X, BasePosition.Y - textBoxHeight));
                    break;

                case Common.MTextAttachment.MiddleLeft:
                    TextBox = new TextBox(
                        BasePosition,
                        new Vector2d(BasePosition.X, BasePosition.Y + textBoxHeight * 0.5f),
                        new Vector2d(BasePosition.X + MaxWidth, BasePosition.Y - textBoxHeight * 0.5f));
                    break;

                case Common.MTextAttachment.MiddleCenter:
                    TextBox = new TextBox(
                        BasePosition,
                        new Vector2d(BasePosition.X - MaxWidth * 0.5f, BasePosition.Y + textBoxHeight * 0.5f),
                        new Vector2d(BasePosition.X + MaxWidth * 0.5f, BasePosition.Y - textBoxHeight * 0.5f));
                    break;

                case Common.MTextAttachment.MiddleRight:
                    TextBox = new TextBox(
                        BasePosition,
                        new Vector2d(BasePosition.X - MaxWidth, BasePosition.Y + textBoxHeight * 0.5f),
                        new Vector2d(BasePosition.X, BasePosition.Y - textBoxHeight * 0.5f));
                    break;

                case Common.MTextAttachment.BottomLeft:
                    TextBox = new TextBox(BasePosition, new Vector2d(BasePosition.X, BasePosition.Y + textBoxHeight),
                        new Vector2d(BasePosition.X + MaxWidth, BasePosition.Y));
                    break;

                case Common.MTextAttachment.BottomCenter:
                    TextBox = new TextBox(
                        BasePosition,
                        new Vector2d(BasePosition.X - MaxWidth * 0.5f, BasePosition.Y + textBoxHeight),
                        new Vector2d(BasePosition.X + MaxWidth * 0.5f, BasePosition.Y));
                    break;

                case Common.MTextAttachment.BottomRight:
                    TextBox = new TextBox(
                        BasePosition,
                        new Vector2d(BasePosition.X - MaxWidth, BasePosition.Y + textBoxHeight),
                        new Vector2d(BasePosition.X, BasePosition.Y));
                    break;

                default:
                    break;
            }
        }

        private void SetRowBasePositions()
        {
            foreach (var row in _rows)
            {
                row.UpdateTranslate(BasePosition);
                row.UpdateTranslate(AttachmentOffset);
            }
        }
        private void SetRowYOffsets()
        {
            double currentYOffset = 0;
            Height = 0;
            DrawingMtextRow currentRow;
            DrawingMtextRow prevRow;

            if (_rows.Count == 1)
            {
                currentRow = _rows[0];
                double y = currentRow.Height + 2 * (currentRow.Height * _mtextLineSpacingFactor);
                Height += y;

                return;
            }

            for (int i = 0; i < _rows.Count; i++)
            {
                if (i == 0)
                {
                    currentRow = _rows[i];
                    double y = currentRow.Height + (currentRow.Height * _mtextLineSpacingFactor);
                    Height += y;

                    continue;
                }

                currentRow = _rows[i];
                prevRow = _rows[i - 1];

                if (i - 1 == _rows.Count)
                {
                    double y = currentRow.Height + (currentRow.Height * _mtextLineSpacingFactor) + (prevRow.Height * _mtextLineSpacingFactor);
                    currentYOffset -= y;
                    Height += y;
                }
                else
                {
                    double y = currentRow.Height + 2 * (currentRow.Height * _mtextLineSpacingFactor) + 2 * (prevRow.Height * _mtextLineSpacingFactor);
                    currentYOffset -= y;
                    Height += y;
                }

                currentRow.UpdateTranslate(new Vector2d(0, currentYOffset));
            }
        }

        private void SetRowXOffsets()
        {
            foreach (var row in _rows)
            {
                row.SetTextSegmentsXOffset();
            }
        }

        public void AddSegment(DrawingMtextSegment segment)
        {
            if (NumberOfRows == 0)
            {
                DrawingMtextRow newRow = new([segment], BasePosition, MaxWidth);
                newRow.GetHeight();
                AddRow(newRow);
            }
            else
            {
                var lastRow = _rows.Last();

                double segmentWidth =
                    segment.StrokeFont?.IsShx == true
                        ? segment.AdvanceWidth
                        : segment.SpaceWidth + segment.Bounds.Width;

                bool shouldWrap =
                    AllowsWrapping &&
                    MaxWidth > 0 &&
                    lastRow.Width + segmentWidth > MaxWidth;

                if (shouldWrap || segment.IsNewLine)
                {
                    DrawingMtextRow newRow = new([segment], BasePosition, MaxWidth);
                    newRow.GetHeight();
                    AddRow(newRow);
                }
                else
                {
                    lastRow.AddSegment(segment);
                    lastRow.GetHeight();
                }
            }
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
                    foreach (var row in _rows)
                    {
                        row.Dispose();
                    }
                    ClearRows();
                }

                disposedValue = true;
            }
        }

        // Override a finalizer only if Dispose(bool disposing) above has code to free unmanaged resources.
        ~DrawingMtextBlock()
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
            GC.SuppressFinalize(this);
        }
        #endregion
    }
}
