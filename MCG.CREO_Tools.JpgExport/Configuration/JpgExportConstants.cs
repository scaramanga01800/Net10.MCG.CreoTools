namespace MCG.CREO_Tools.JpgExport.Configuration
{
    public static class JpgExportConstants
    {
        public const string MainDictionary = "JpgExportDictionary.xaml";

        // Formats d'export (valeur = extension du fichier)
        public const string FormatJpg = "jpg";
        public const string FormatTiff = "tif";
        public const string FormatBmp = "bmp";

        // Taille de l'image pour les exports TIFF/BMP via l'API Creo (en pouces).
        // Taille en pixels = taille en pouces x DPI sélectionné.
        public const double RasterImageWidthInch = 8.0;
        public const double RasterImageHeightInch = 6.0;
    }
}
