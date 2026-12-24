using System;
using System.IO;
using System.Threading.Tasks;
using Windows.Media.Ocr;
using Windows.Graphics.Imaging;
using Windows.Storage.Streams;
namespace SnipLite {
 static class TextScan {
    static async Task<T> Wait<T>(Windows.Foundation.IAsyncOperation<T> op) {
        while(op.Status==Windows.Foundation.AsyncStatus.Started) await Task.Delay(15);
        try { return op.GetResults(); } finally { op.Close(); }
    }
    public static async Task<string> Read(byte[] png) {
        var engine=OcrEngine.TryCreateFromUserProfileLanguages();
        if(engine==null) throw new Exception("请在 Windows 语言设置中安装文字识别语言包。");
        using(var stream=new InMemoryRandomAccessStream()){
            using(var writer=new DataWriter(stream)){
                writer.WriteBytes(png);
                await Wait(writer.StoreAsync());
                writer.DetachStream();
            }
            stream.Seek(0);
            var decoder=await Wait(BitmapDecoder.CreateAsync(stream));
            using(var bitmap=await Wait(decoder.GetSoftwareBitmapAsync(BitmapPixelFormat.Bgra8,BitmapAlphaMode.Ignore))){
                var result=await Wait(engine.RecognizeAsync(bitmap));
                var lines=new System.Collections.Generic.List<string>();
                foreach(var line in result.Lines) lines.Add(System.Text.RegularExpressions.Regex.Replace(line.Text, @"(?<=[\u3400-\u9fff]) +(?=[\u3400-\u9fff])", ""));
                return string.Join(Environment.NewLine,lines);
            }
        }
    }
 }
}



