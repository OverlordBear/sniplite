using System;
using System.IO;
using System.Drawing;
using ScreenRecorderLib;

namespace SnipLite {
    static class Engine {
        public static Recorder Create(string device, IntPtr window, Rectangle crop, int fps,
              bool speaker, bool mic, bool cursor, bool hw, string diagnostics, long sourcePixels=0) {
            var o = RecorderOptions.Default;
            RecordingSourceBase src;
            if (window != IntPtr.Zero) {
                src = new WindowRecordingSource(window) {
                    
                    IsCursorCaptureEnabled = cursor, IsBorderRequired = true
                };
            } else {
                src = new DisplayRecordingSource(device) {
                    RecorderApi = RecorderApi.DesktopDuplication, IsCursorCaptureEnabled = cursor
                };
            }
            o.SourceOptions.RecordingSources.Add(src);
            if (crop.Width>0) {
                o.OutputOptions.SourceRect = new ScreenRect(crop.X,crop.Y,crop.Width & ~1,crop.Height & ~1);
            }
            var v = o.VideoEncoderOptions;
            v.Framerate=fps;
            v.IsFixedFramerate=false;
            v.IsHardwareEncodingEnabled=hw;
            v.IsMp4FastStartEnabled=false;
            v.Encoder=new H264VideoEncoder { BitrateMode=H264BitrateControlMode.CBR };
            long pixels = crop.Width>0 ? (long)crop.Width*crop.Height : (sourcePixels>0?sourcePixels:1920L*1080);
            v.Bitrate=(int)Math.Max(3000000,Math.Min(50000000,pixels*fps*0.115));
            o.MouseOptions.IsMousePointerEnabled=cursor;
            o.AudioOptions.IsAudioEnabled=speaker || mic;
            if (speaker) o.AudioOptions.AudioSources.Add(LoopbackAudioSource.Default);
            if (mic) o.AudioOptions.AudioSources.Add(CaptureAudioSource.Default);
            if(diagnostics!=null) {
                o.LogOptions.IsLogEnabled=true;
                o.LogOptions.LogFilePath=diagnostics;
                o.LogOptions.LogSeverityLevel=LogLevel.Debug;
            }
            return Recorder.CreateRecorder(o);
        }
    }
}
