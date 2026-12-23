using System.Collections.Concurrent;
namespace DarkBlue;

// Exactly one worker writes. The UI never waits for a decode, including on stop.
sealed class FrameBuffer : IDisposable {
    public sealed record Picture(double Time,byte[] Data);
    readonly ConcurrentQueue<Picture> queue=new();
    readonly ConcurrentQueue<byte[]> recycled=new();
    readonly SemaphoreSlim slots=new(8);
    readonly CancellationTokenSource stop=new();
    readonly TaskCompletionSource warm=new(TaskCreationOptions.RunContinuationsAsynchronously);
    public Task Ready=>warm.Task;
    public readonly int Width,Height;
    public Exception? Error;
    public readonly Task Worker;
    public int Count=>queue.Count;
    public FrameBuffer(Preview preview,Project project,double start,int width,int height){
        Width=width;Height=height;
        var layers=project.Clips.Where(c=>c.Kind is "video" or "image"&&!project.Tracks[c.Track].Hidden).OrderBy(c=>c.Track).ToList();
        var end=project.Duration;int fps=project.Fps;
        var ct=stop.Token;
        Worker=Task.Run(()=>{
            try{
                var visible=new List<Clip>();var upcoming=new List<Clip>();
                var ordered=layers.OrderBy(c=>c.Start).ToList();
                for(long n=0;start+(double)n/fps<end-1e-8;n++){
                    slots.Wait(ct);
                    var t=start+(double)n/fps;
                    visible.Clear();upcoming.Clear();
                    foreach(var next in ordered){
                        if(next.Start>t+.65||upcoming.Count>=2)break;
                        if(next.Start>t)upcoming.Add(next);
                    }
                    foreach(var c in layers)if(t>=c.Start&&t<c.End)visible.Add(c);
                    if(!recycled.TryDequeue(out var copy))copy=new byte[width*height*4];
                    lock(preview){
                        ct.ThrowIfCancellationRequested();
                        var frame=preview.Frame(visible,t,width,height,fps,ct,upcoming);
                        System.Buffer.BlockCopy(frame,0,copy,0,copy.Length);
                    }
                    queue.Enqueue(new Picture(t,copy));
                    if(n>=3)warm.TrySetResult();
                }
                warm.TrySetResult();
            }catch(Exception)when(ct.IsCancellationRequested){warm.TrySetCanceled(ct);}
            catch(Exception e){Error=e;warm.TrySetException(e);}
        });
    }
    public Picture? Take(double time){
        Picture? latest=null;
        while(queue.TryPeek(out var p)&&p.Time<=time+1e-6&&queue.TryDequeue(out var frame)){
            if(latest!=null)Release(latest);
            latest=frame;
        }
        return latest;
    }
    public void Release(Picture p){recycled.Enqueue(p.Data);slots.Release();}
    public void Dispose(){
        _=stop.CancelAsync();warm.TrySetCanceled();
    }
}
