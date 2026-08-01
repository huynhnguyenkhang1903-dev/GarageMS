using System;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace GarageMS
{
    /// <summary>
    /// GTextBox - TextBox hỗ trợ PlaceholderText (cảnh báo nhập) cho .NET Framework 4.8.
    /// </summary>
    public class GTextBox : TextBox
    {
        private const int EM_SETCUEBANNER = 0x1501;

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, string lParam);

        private string _placeholderText = "";

        [Browsable(true)]
        [DefaultValue("")]
        [Description("Văn bản gợi ý hiển thị khi TextBox trống.")]
        public string PlaceholderText
        {
            get { return _placeholderText; }
            set
            {
                _placeholderText = value ?? "";
                SetPlaceholder();
            }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            SetPlaceholder();
        }

        private void SetPlaceholder()
        {
            if (IsHandleCreated)
                SendMessage(Handle, EM_SETCUEBANNER, (IntPtr)1, _placeholderText);
        }
    }
}
