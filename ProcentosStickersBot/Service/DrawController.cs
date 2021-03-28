using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Linq;
using ProcentosStickersBot.Settings;
using Rectangle = System.Drawing.Rectangle;

namespace ProcentosStickersBot.Service
{
    public enum ChartColor
    {
        None = 0,
        Green = 1,
        Red = 2
    }

    public class DrawController
    {
        private readonly TemplateStickerSettings _settings;

        private readonly Color _green = Color.FromArgb(55, 125, 42);
        private readonly Color _red = Color.FromArgb(200, 51, 27);

        public DrawController(TemplateStickerSettings settings)
        {
            _settings = settings;
        }

        public void CropImageAndSave(string path, ImageFormat imageFormat, SmoothingMode smoothingMode)
        {
            Bitmap croppedImage;
            using (var originalImage = new Bitmap(path))
            {
                var crop = new Rectangle(0, 0, _settings.ImageWidth, _settings.ImageHeight);
                croppedImage = originalImage.Clone(crop, originalImage.PixelFormat);
            }

            var roundedImage = new Bitmap(croppedImage.Width, croppedImage.Height);
            using (var g = Graphics.FromImage(roundedImage))
            {
                g.Clear(Color.Empty);
                g.SmoothingMode = smoothingMode;
                var brush = new TextureBrush(croppedImage);
                var gp = new GraphicsPath();
                gp.AddArc(_settings.StartStickerByX, _settings.StartStickerByY, _settings.CornerRadius, _settings.CornerRadius, 180, 90);
                gp.AddArc(_settings.StartStickerByX + _settings.StickerWidth - _settings.CornerRadius, _settings.StartStickerByY, _settings.CornerRadius, _settings.CornerRadius, 270, 90);
                gp.AddArc(_settings.StartStickerByX + _settings.StickerWidth - _settings.CornerRadius, _settings.StartStickerByY + _settings.StickerHeight - _settings.CornerRadius, _settings.CornerRadius, _settings.CornerRadius, 0, 90);
                gp.AddArc(_settings.StartStickerByX, _settings.StartStickerByY + _settings.StickerHeight - _settings.CornerRadius, _settings.CornerRadius, _settings.CornerRadius, 90, 90);
                g.FillPath(brush, gp);
            }

            roundedImage.Save(path, imageFormat);
            roundedImage.Dispose();
            croppedImage.Dispose();
        }

        public void CreateChartAndSave(List<(DateTime date, double price)> historyDataSet, ChartColor chartColor)
        {
            var dataX = historyDataSet.Select(s => (double)s.date.Ticks).ToArray();
            var dataY = historyDataSet.Select(s => s.price).ToArray();

            var plt = new ScottPlot.Plot(873, 428); // Do not change.
            plt.Grid(false, Color.Transparent);
            plt.Style(Color.Transparent, Color.Transparent, Color.Transparent, Color.Transparent, Color.Transparent, Color.Transparent);
            plt.PlotScatter(dataX, dataY, chartColor == ChartColor.Green ? _green : _red, 4D);
            plt.SaveFig(_settings.ChartPngPath);

            Bitmap croppedImage;
            using (var originalImage = new Bitmap(_settings.ChartPngPath))
            {
                var crop = new Rectangle(60, 20, 793, 368); // Do not change.
                croppedImage = originalImage.Clone(crop, originalImage.PixelFormat);
            }

            var roundedImage = new Bitmap(croppedImage.Width, croppedImage.Height);
            using (var g = Graphics.FromImage(roundedImage))
            {
                g.Clear(Color.Empty);
                g.SmoothingMode = SmoothingMode.HighQuality;
                var brush = new TextureBrush(croppedImage);
                var gp = new GraphicsPath();
                gp.AddRectangle(new Rectangle(0, 0, 873, 428));
                g.FillPath(brush, gp);
            }

            roundedImage.Save(_settings.ChartPngPath);
            roundedImage.Dispose();
            croppedImage.Dispose();
        }
    }
}
