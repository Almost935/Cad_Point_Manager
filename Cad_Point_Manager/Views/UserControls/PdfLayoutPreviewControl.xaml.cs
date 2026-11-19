using Cad_Point_Manager.Controls.D3DControl;
using Cad_Point_Manager.Extensions;
using Cad_Point_Manager.Helpers;
using Cad_Point_Manager.Models;
using Cad_Point_Manager.Models.Printing;
using Cad_Point_Manager.Services.Exporting;
using System.IO;
using System.Windows;
using System.Windows.Controls;

namespace Cad_Point_Manager.Views.UserControls
{
    /// <summary>
    /// Interaction logic for PdfLayoutPreviewControl.xaml
    /// </summary>
    public partial class PdfLayoutPreviewControl : UserControl
    {
        #region Fields
        private readonly LayoutPreviewService _previewService = new();
        #endregion

        #region Dependency Properties
        public static readonly DependencyProperty RendererProperty =
            DependencyProperty.Register(
                nameof(Renderer),
                typeof(D3dDxfControl),
                typeof(PdfLayoutPreviewControl),
                new PropertyMetadata(null));
        public D3dDxfControl? Renderer
        {
            get => (D3dDxfControl?)GetValue(RendererProperty);
            set => SetValue(RendererProperty, value);
        }

        public static readonly DependencyProperty CadManagerProperty =
            DependencyProperty.Register(
                nameof(CadManager),
                typeof(CadManager),
                typeof(PdfLayoutPreviewControl),
                new PropertyMetadata(null));
        public CadManager CadManager
        {
            get => (CadManager)GetValue(CadManagerProperty);
            set => SetValue(CadManagerProperty, value);
        }

        public static readonly DependencyProperty ActiveLayoutProperty =
            DependencyProperty.Register(
                nameof(ActiveLayout),
                typeof(Layout),
                typeof(PdfLayoutPreviewControl),
                new PropertyMetadata(null));
        public Layout? ActiveLayout
        {
            get => (Layout?)GetValue(ActiveLayoutProperty);
            set => SetValue(ActiveLayoutProperty, value);
        }

        public static readonly DependencyProperty ScenesProperty =
            DependencyProperty.Register(
                nameof(Scenes),
                typeof(IEnumerable<Scene>),
                typeof(PdfLayoutPreviewControl),
                new PropertyMetadata(null, OnLayoutChanged));
        public IEnumerable<Scene>? Scenes
        {
            get => (IEnumerable<Scene>?)GetValue(ScenesProperty);
            set => SetValue(ScenesProperty, value);
        }

        public static readonly DependencyProperty ViewportWidthProperty =
            DependencyProperty.Register(
                nameof(ViewportWidth),
                typeof(double),
                typeof(PdfLayoutPreviewControl),
                new PropertyMetadata(0.00, OnViewportSizeChanged));
        public double ViewportWidth
        {
            get => (double)GetValue(ViewportWidthProperty);
            set => SetValue(ViewportWidthProperty, value);
        }

        public static readonly DependencyProperty ViewportHeightProperty =
            DependencyProperty.Register(
                nameof(ViewportHeight),
                typeof(double),
                typeof(PdfLayoutPreviewControl),
                new PropertyMetadata(0.00, OnViewportSizeChanged));
        public double ViewportHeight
        {
            get => (double)GetValue(ViewportHeightProperty);
            set => SetValue(ViewportHeightProperty, value);
        }
        #endregion

        #region Constructors
        public PdfLayoutPreviewControl()
        {
            InitializeComponent();
        }
        #endregion

        #region Methods

        public void Rebuild()
        {
            if (ActiveLayout == null || CadManager == null)
                return;

            var layout = ActiveLayout;
            var cadManager = CadManager;

            int renderWidth = Math.Max(1, (int)Math.Round(
                layout.PageWidth *
                GlobalHelperProperties.PdfPreviewDpi));

            int renderHeight = Math.Max(1, (int)Math.Round(
                layout.PageHeight *
                GlobalHelperProperties.PdfPreviewDpi));

            var worldToPdf =
                LayoutPdfVectorExporter.BuildWorldToPdfFromCamera(
                    layout, cadManager, layout.Viewport.Scene.Bounds);

            using var pdf =
                LayoutPdfVectorExporter.ExportToStream(layout, cadManager, worldToPdf);

            var bitmap = _previewService.RenderPreview(
                pdf, renderWidth, renderHeight, GlobalHelperProperties.PdfPreviewDpi);

            LayoutPreviewImage.Source = bitmap;
        }



        private int _previewVersion;

        public async Task RebuildAsync()
        {
            // This method is intended to begin on the WPF UI thread.
            int version = ++_previewVersion;

            if (ActiveLayout == null || CadManager == null)
                return;

            var layout = ActiveLayout;
            var cadManager = CadManager;

            int renderWidth = Math.Max(1, (int)Math.Round(
                layout.PageWidth *
                GlobalHelperProperties.PdfPreviewDpi));

            int renderHeight = Math.Max(1, (int)Math.Round(
                layout.PageHeight *
                GlobalHelperProperties.PdfPreviewDpi));

            var worldToPdf =
                LayoutPdfVectorExporter.BuildWorldToPdfFromCamera(
                    layout,
                    cadManager,
                    layout.Viewport.Scene.Bounds);

            // Read drawing data and generate the PDF
            // on the UI thread.
            byte[] pdfBytes;

            using (var pdf =
                LayoutPdfVectorExporter.ExportToStream(
                    layout,
                    cadManager,
                    worldToPdf))
            {
                pdfBytes = pdf.ToArray();
            }

            // Only rasterize the completed PDF in the background.
            var bitmap = await Task.Run(() =>
            {
                using var pdf = new MemoryStream(
                    pdfBytes, writable: false);

                return _previewService.RenderPreview(
                    pdf,
                    renderWidth,
                    renderHeight,
                    GlobalHelperProperties.PdfPreviewDpi);
            });

            // An older rebuild should not replace a newer preview.
            if (version != _previewVersion ||
                Dispatcher.HasShutdownStarted ||
                Dispatcher.HasShutdownFinished)
            {
                return;
            }

            LayoutPreviewImage.Source = bitmap;
        }

        private static void OnLayoutChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is PdfLayoutPreviewControl c)
            {
                //_ = c.RebuildAsync();
                c.Rebuild();
            }
        }
        private static void OnViewportSizeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is PdfLayoutPreviewControl c)
            {

            }
        }
        #endregion
    }
}
