using System.Drawing;
using System.IO;
using System.Reflection;

namespace GarageMS
{
    /// <summary>
    /// UiResources - Tải tài nguyên nhúng (logo, icon) của ứng dụng.
    /// </summary>
    internal static class UiResources
    {
        private static Image _logo;
        private static Icon _icon;

        /// <summary>Logo gara (ảnh PNG).</summary>
        public static Image Logo
        {
            get
            {
                if (_logo == null) _logo = LoadImage("GarageMS.Resources.garage.png");
                return _logo;
            }
        }

        /// <summary>Icon ứng dụng (ICO).</summary>
        public static Icon Icon
        {
            get
            {
                if (_icon == null)
                {
                    using (var stream = LoadStream("GarageMS.Resources.garage.ico"))
                        if (stream != null) _icon = new Icon(stream);
                }
                return _icon;
            }
        }

        private static Image LoadImage(string resourceName)
        {
            using (var stream = LoadStream(resourceName))
                return stream != null ? Image.FromStream(stream) : null;
        }

        private static Stream LoadStream(string resourceName)
        {
            try
            {
                return Assembly.GetExecutingAssembly().GetManifestResourceStream(resourceName);
            }
            catch
            {
                return null;
            }
        }
    }
}
