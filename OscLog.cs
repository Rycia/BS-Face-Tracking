using System;
using System.Collections.Concurrent;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;

namespace BSFaceTracking
{
    internal sealed class OscLog : IDisposable
    {
        internal const int Limit=1000000;
        struct Entry
        {
            internal DateTime Time;
            internal string Text;
            internal float? Value;
        }
        readonly BlockingCollection<Entry> pending=new BlockingCollection<Entry>(16384);
        readonly Thread writer;
        readonly string path;
        int dropped;
        internal volatile string Error;
        internal OscLog(string path)
        {
            this.path=path;
            writer=new Thread(Write){IsBackground=true,Name="BS Face Tracking OSC log"};
            writer.Start();
        }
        internal void Record(string text,float? value=null)
        {
            if(Error==null && !pending.TryAdd(new Entry{Time=DateTime.Now,Text=text,Value=value}))
                Interlocked.Increment(ref dropped);
        }
        void Write()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                var tail=new byte[Limit*9/10];
                using(var stream=new FileStream(path,FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.ReadWrite|FileShare.Delete))
                {
                    var batch=new StringBuilder();
                    while(!pending.IsCompleted)
                    {
                        if(!pending.TryTake(out var item,100))continue;
                        var start=item.Time;
                        do
                        {
                            batch.Append(item.Time.ToString("yyyy-MM-dd HH:mm:ss.fff",CultureInfo.InvariantCulture))
                                .Append(item.Value.HasValue?" IN ":" ").Append(item.Text);
                            if(item.Value.HasValue)batch.Append(' ').Append(item.Value.Value.ToString("G7",CultureInfo.InvariantCulture));
                            batch.AppendLine();
                            int lost=Interlocked.Exchange(ref dropped,0);
                            if(lost>0)batch.Append(item.Time.ToString("yyyy-MM-dd HH:mm:ss.fff",CultureInfo.InvariantCulture))
                                .Append(" dropped ").Append(lost).AppendLine(" entries");
                        } while(batch.Length<32768 && (item.Time-start).TotalMilliseconds<100 && pending.TryTake(out item,20));
                        var bytes=Encoding.UTF8.GetBytes(batch.ToString());
                        batch.Clear();
                        if(stream.Length+bytes.Length>Limit)
                        {
                            // Keep complete recent lines and leave room for subsequent batches.
                            int count=Math.Min((int)Math.Min(stream.Length,Limit),Limit*9/10);
                            stream.Position=stream.Length-count;
                            int read=0;
                            while(read<count)
                            {
                                int n=stream.Read(tail,read,count-read);
                                if(n==0)break;
                                read+=n;
                            }
                            int first=Array.IndexOf(tail,(byte)'\n',0,read)+1;
                            stream.Position=0;
                            if(first>0)stream.Write(tail,first,read-first);
                            stream.SetLength(stream.Position);
                        }
                        stream.Position=stream.Length;
                        stream.Write(bytes,0,bytes.Length);
                        stream.Flush();
                    }
                }
            }
            catch(Exception e){Error=e.Message;}
        }
        public void Dispose()
        {
            pending.CompleteAdding();
            if(writer.Join(500))pending.Dispose();
        }
    }
}
