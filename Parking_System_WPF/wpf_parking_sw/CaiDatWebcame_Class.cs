using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace wpf_parking_sw
{
    public static class CaiDatWebcame_Class
    {
        public static int SelectedWebcamIndex { get; set; } = 0; // Default to webcam 0
        public static int FrameWidth { get; set; } = 640; // Default resolution
        public static int FrameHeight { get; set; } = 480;
        public static double Fps { get; set; } = 30;
    }
}
