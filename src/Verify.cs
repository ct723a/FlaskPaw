using System;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Collections.Generic;

namespace FlaskPaw{
    class Verify{
        static void TestLog(){
            string f=System.IO.Path.Combine(System.IO.Path.GetTempPath(),Guid.NewGuid()+".log");
            var r=new LogReader(f); int count=0;
            Action<Activity> test=a=>{
                Reading v=r.Poll();if(v.Kind!=a)throw new Exception("Unexpected "+v.Kind+" instead of "+a);
                Console.WriteLine("OK  "+(++count)+"  "+v.Detail);
            };
            try{
                test(Activity.Missing);
                File.WriteAllText(f,"free energy TOTEN = -30.0\n");test(Activity.Waiting);
                File.AppendAllText(f,"   DAV:  2    -3.0E+01\n");test(Activity.Running);
                File.AppendAllText(f,"   1 F=   -3.20 E0= -12.03\n");test(Activity.Notes);
                File.AppendAllText(f," reached required accuracy - stopping structural energy minimisation\n");test(Activity.Notes);
                File.AppendAllText(f," General timing and accounting informa");test(Activity.Notes);
                File.AppendAllText(f,"tions for this job:\n");test(Activity.Ended);
                File.WriteAllText(f," FATAL ERROR: fixture\n");test(Activity.Error);
                File.AppendAllText(f," General timing and accounting informations for this job:\n");test(Activity.Error);
                File.WriteAllText(f," vasp.6.3\n -- Iteration 12(  4) --\n");test(Activity.Running);
                File.SetLastWriteTimeUtc(f,DateTime.UtcNow.AddMinutes(-5));test(Activity.Waiting);
                File.AppendAllText(f,new string('x',110000)+"\n RMM:  3  1.5E+02\n");test(Activity.Running);
                File.Delete(f);test(Activity.Missing);
                File.WriteAllText(f,"0 errors found\n");test(Activity.Waiting);
                File.AppendAllText(f,"ZBRENT: fatal error in bracketing\n");test(Activity.Error);
            }finally{if(File.Exists(f))File.Delete(f);}
        }
        static string[] titles={"待机","观察试管","记录数据","跳跃庆祝","异常提醒","","早安 · 咖啡","午间 · 外卖","伸个懒腰","晚安"};
        static void Assert(bool ok,string name){if(!ok)throw new Exception(name);Console.WriteLine("OK  "+name);}
        static void Integration(){
            var sched=new Routine();
            var d=new DateTime(2026,12,30);
            Assert(sched.Choose(d.AddHours(8),1,1,true)==6,"coffee");
            Assert(sched.Choose(d.AddHours(9),1,1,true)==-1,"no repeat");
            Assert(sched.Choose(d.AddHours(12),1,1,true)==7,"lunch");
            sched.Used=3599;
            Assert(sched.Choose(d.AddHours(14),1,0,true)==8,"hourly break");
            sched.Used=3599;
            Assert(sched.Choose(d.AddHours(15),1,320,true)==-1 && sched.Used==0,"idle reset");
            Assert(sched.Choose(d.AddHours(22),1,0,true)==9 && sched.Choose(d.AddDays(1),1,0,true)==-1,"night");
            string tmp=Path.Combine(Path.GetTempPath(),"FlaskPawTest-"+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tmp);
            var book=new Plans(tmp);
            var due=new Plan{Title="奖学金答辩",At=d.AddDays(10),Gradual=true};
            book.Items.Add(due);
            Assert(book.Save(),"save local schedule");
            book=new Plans(tmp);due=book.Items[0];
            Assert(due.Title=="奖学金答辩" && book.Pick(d)==null,"reload schedule");
            var at=due.At.AddDays(-7);
            Assert(book.Pick(at)==due && due.Stage(at)==0,"seven days");
            book.Mark(due,at,false);
            Assert(book.Pick(at)==null && due.Stage(due.At.AddHours(-24))==1,"day ahead");
            Assert(due.Stage(due.At.AddHours(-1))==2&&due.Stage(due.At.AddMinutes(-10))==3,"hour and ten minutes");
            book.Mark(due,due.At.AddMinutes(-9),true);
            Assert(book.Pick(due.At.AddMinutes(-8))==null&&book.Pick(due.At)==due,"snooze does not hide deadline");
            book.Mark(due,due.At,true);
            Assert(book.Pick(due.At.AddMinutes(10))==due,"snooze at time");
            book.Mark(due,due.At.AddMinutes(10),false);
            Assert(new Plans(tmp).Pick(due.At.AddMinutes(11))==null,"persistent acknowledgement");
            var recurring=new Plan{Title="组会",At=d,Weekly=true,Gradual=false};
            Assert(recurring.Stage(d.AddHours(1))==-1&&recurring.At==d.AddDays(7)&&recurring.Stage(d.AddDays(7))==4,"weekly rollover");
            var delayed=new Plan{Title="答辩",At=d,Weekly=false,Last=4,Snooze=d.AddMinutes(35)};
            var late=new Plans(tmp);late.Items.Clear();late.Items.Add(delayed);
            Assert(late.Pick(d.AddMinutes(34))==null && late.Pick(d.AddMinutes(35).AddSeconds(1))==delayed,"snooze across catch-up cutoff");
            var week=new Plan{Title="周会",At=d,Weekly=true};
            Assert(week.Stage(d.AddDays(7).AddMinutes(30))==4 && week.At==d.AddDays(7),"weekly catch-up boundary");
            File.Delete(book.Store);
            string file=Path.Combine(tmp,"results.csv");
            File.WriteAllText(file,"epoch,loss\n1,0.450\n2,0.32\n3,0.");
            Assert(new EpochCsv(file).Poll().Detail=="epoch 2 · 0.32","training CSV ignores partial writes");
            var feed=new Signals(file);
            File.WriteAllText(file,"paw2\tprogress\t5\t10\t0.1234\n");
            Assert(feed.Poll().Detail=="5/10 · L 0.1234","live Python feed");
            Assert(Signals.Decode("paw2\tprogress\t8\t8\t0.0001234",0).Detail=="8/8 · L 0.0001234","small decimal loss");
            Assert(Signals.Decode("paw2\tprogress\t8\t8\t-1.234e-102",0).Detail=="8/8 · L -1.234e-102","small scientific loss");
            Assert(Signals.Decode("paw2\tprogress\t8\t8\tNaN",0).Detail=="8/8","ignore invalid loss");
            Assert(Signals.Decode("paw2\tdone\t0\t0\t-",0).Kind==Activity.Ended,"Python complete");
            Assert(Signals.Decode("paw2\tcell_error\t0\t0\t-",0).Kind==Activity.Error,"notebook error");
            Assert(Signals.Decode("paw2\tdone\t0\t0\t-",60).Kind==Activity.Waiting,"expired");
            Assert(Signals.Decode("not an event",0).Kind==Activity.Waiting,"malformed signal");
            using(var proc=System.Diagnostics.Process.GetCurrentProcess()){
                var ent=new TaskTarget.Entry{Pid=proc.Id,Started=proc.StartTime.ToUniversalTime(),Name="test"};
                Assert(new TaskTarget(ent).Poll().Kind==Activity.Running,"selected PID");
                ent.Started=DateTime.UtcNow.AddDays(-10);
                Assert(new TaskTarget(ent).Poll().Detail=="进程已退出","PID reuse");
            }
            var fig=Path.Combine(tmp,"example.png");
            using(var pics=new Figures(tmp)){
                using(var b=new Bitmap(4,4)) b.Save(fig,ImageFormat.Png);
                Reading r=null;
                for(int i=0;i<25&&r==null;i++){System.Threading.Thread.Sleep(100);r=pics.Poll();}
                Assert(r!=null&&r.Detail=="新图 · PNG","figure directory");
            }
            File.Delete(fig);File.Delete(file);Directory.Delete(tmp);
        }
        static Color paper=Color.FromArgb(232,243,243);
        static void Main(string[] args) {
            if(args.Length==2 && args[0]=="read"){Console.OutputEncoding=System.Text.Encoding.UTF8;Console.WriteLine(new Signals(args[1]).Poll().Detail);return;}
            TestLog();Integration();
            using(var art=new Art()){
                using(var b=new Bitmap(1440,608))using(var g=Graphics.FromImage(b)){
                    g.Clear(paper);
                    int[] slides={1,6,7,8,9,0,2,6,7,3};
                    for(int i=0;i<slides.Length;i++)using(var tile=new Bitmap(304,304))using(var p=Graphics.FromImage(tile)){
                        var a=(Activity)slides[i];
                        art.Draw(p,304,1.65,a,i>=5?3.05:1.0,a,titles[(int)a],Color.Transparent);
                        g.DrawImageUnscaled(tile,(i%5)*284+10,(i/5)*304);
                    }
                    b.Save("checks/Preview.png",ImageFormat.Png);
                }
                using(var b=new Bitmap(1280,780))using(var g=Graphics.FromImage(b)){
                    g.Clear(paper);
                    double[] steps={.04,.11,.2,.27,.33,.39,.49,.59,.66,.74,.81,.88};
                    for(int i=0;i<12;i++)using(var tile=new Bitmap(260,260))using(var p=Graphics.FromImage(tile)){
                        art.Draw(p,260,steps[i]+2,Activity.Ended,steps[i],Activity.Waiting,"",Color.Transparent);
                        g.DrawImageUnscaled(tile,(i%4)*320+30,(i/4)*260);
                    }
                    b.Save("checks/jump-frames.png",ImageFormat.Png);
                }
                using(var b=new Bitmap(1280,340))using(var g=Graphics.FromImage(b)){
                    g.Clear(paper);
                    string[] samples={"摸摸耳朵，充个电","答辩 · 1 天后","组会 · 10 分钟后","到时间了，我给你加油"};
                    Activity[] modes={Activity.Pat,Activity.Coffee,Activity.Running,Activity.Pat};
                    for(int i=0;i<4;i++)using(var tile=new Bitmap(340,340))using(var p=Graphics.FromImage(tile)){
                        art.Reminder=new[]{-1,1,3,4}[i];
                        art.Draw(p,340,1.05,modes[i],2,modes[i],samples[i],Color.Transparent);
                        g.DrawImageUnscaled(tile,320*i+6,0);
                    }
                    art.Reminder=-1;
                    b.Save("checks/Reminder.png",ImageFormat.Png);
                }
                CheckCaptions(art);
                CheckReactions(art);
                if(args.Length>0)Movie(art);
            }
        }
        static void CheckCaptions(Art art) {
            var backgrounds=new[]{Color.FromArgb(243,248,246),Color.FromArgb(66,126,239),Color.FromArgb(32,42,56)};
            var poses=new[]{Activity.Notes,Activity.Coffee,Activity.Pat};
            var labels=new[]{"灵感我先替你记着","这杯给你","有我陪着呢"};
            using(var b=new Bitmap(960,320))using(var g=Graphics.FromImage(b)) {
                for(int i=0;i<3;i++)using(var tile=new Bitmap(320,320,PixelFormat.Format32bppPArgb))
                using(var p=Graphics.FromImage(tile)) {
                    using(var fill=new SolidBrush(backgrounds[i]))g.FillRectangle(fill,i*320,0,320,320);
                    art.Draw(p,320,1.05,poses[i],i==1?1.0:1.45,poses[i],labels[i],Color.Transparent);
                    g.DrawImageUnscaled(tile,i*320,0);
                }
                b.Save("checks/Caption.png",ImageFormat.Png);
            }
            using(var lineup=new Bitmap(1120,200))
            using(var draw=Graphics.FromImage(lineup)) {
                draw.Clear(backgrounds[1]);
                int left=0;
                foreach(int size in new[]{160,240,320,400}) {
                    using(var tile=new Bitmap(size,size,PixelFormat.Format32bppPArgb))
                    using(var p=Graphics.FromImage(tile)) {
                        int top=0;
                        foreach(var label in new[]{"这杯给你","奖学金答辩第一次预… · 10 分钟后","epoch 20/50 · L 0.1234"," "}) {
                            art.Draw(p,size,1,Activity.Coffee,2.8,Activity.Coffee,label,Color.Transparent);
                            draw.DrawImage(tile,new Rectangle(left,top,size,50),0,size-50,size,50,GraphicsUnit.Pixel);
                            top+=50;
                            int lit=0,run=0,maxRun=0;
                            for(int y=size*9/10;y<size;y++)for(int x=0;x<size;x++){
                                byte alpha=tile.GetPixel(x,y).A;
                                run=alpha>=220 ? run+1 : 0;
                                maxRun=Math.Max(maxRun,run);
                                if(alpha<24)continue;
                                if(x==0 || x==size-1 || y==size-1)throw new Exception("Clipped caption: "+label+" "+x+" "+y);
                                lit++;
                            }
                            if((lit==0)!=String.IsNullOrWhiteSpace(label))throw new Exception("Caption visibility: "+label);
                            if(label=="这杯给你" && maxRun>size*.26)throw new Exception("Solid caption backing");
                        }
                    }
                    left+=size;
                    Console.WriteLine("OK  transparent captions at "+size+" px");
                }
                lineup.Save("checks/caption-sizes.png",ImageFormat.Png);
            }
        }
        static int Changed(Bitmap a,Bitmap b,int top,int bottom) {
            int diff=0;
            for(int y=top;y<bottom;y++)for(int x=0;x<a.Width;x++)
                if(a.GetPixel(x,y)!=b.GetPixel(x,y))diff++;
            return diff;
        }
        static void CheckReactions(Art art) {
            Assert(Reactions.TaskEvent(new Reading(Activity.Notes,"15/300 · L 0.084"))==Reaction.None,"progress stays clear");
            Assert(Reactions.TaskEvent(new Reading(Activity.Notes,"进程已退出"))==Reaction.None,"no success assumption for process exit");
            Assert(Reactions.TaskEvent(new Reading(Activity.Notes,"图已导出"))==Reaction.Inspect,"plot reaction");
            Assert(Reactions.TaskEvent(new Reading(Activity.Notes,"新图 · PNG"))==Reaction.Inspect,"folder reaction");
            Assert(Reactions.TaskEvent(new Reading(Activity.Error,"单元格出错"))==Reaction.Tears,"error reaction");
            Assert(Reactions.TaskEvent(new Reading(Activity.Ended,"任务完成"))==Reaction.Stars,"completion reaction");
            var actions=new[]{Activity.Pat,Activity.Coffee,Activity.Lunch,Activity.Notes,Activity.Ended,Activity.Error,Activity.Tired,Activity.Stretch,Activity.Running};
            var lines=new[]{"贴贴，充个电","这杯给你","我先偷偷吃一口","这轮我陪你等","任务完成","单元格出错","夜深了，我陪你收尾","一起伸个懒腰吧","预览 · 观察试管"};
            Color[] grounds={Color.FromArgb(241,248,246),Color.FromArgb(66,126,239),Color.FromArgb(32,42,56)};
            foreach(int size in new[]{160,240,320,400})
            using(var grid=new Bitmap(3*size,3*size))
            using(var bg=Graphics.FromImage(grid))
            using(var a=new Bitmap(size,size,PixelFormat.Format32bppPArgb))
            using(var b=new Bitmap(size,size,PixelFormat.Format32bppPArgb))
            using(var g=Graphics.FromImage(a))
            using(var h=Graphics.FromImage(b)) {
                for(int i=0;i<9;i++) {
                    Activity pose=actions[i];
                    var emotion=Reactions.Interactive(pose);
                    if((int)emotion!=i)throw new Exception("wrong sticker order");
                    art.Draw(g,size,1.35,pose,1.1,pose,lines[i],Color.Transparent,emotion,1.1);
                    art.Draw(h,size,1.35,pose,1.1,pose,lines[i],Color.Transparent);
                    if(Changed(a,b,0,size/2)<100 || Changed(a,b,9*size/10,size)<10)throw new Exception("Missing expression "+i+" / "+size);
                    int x=i%3*size,y=i/3*size;
                    using(var brush=new SolidBrush(grounds[i%3]))bg.FillRectangle(brush,x,y,size,size);
                    bg.DrawImageUnscaled(a,x,y);
                }
                grid.Save(size==320?"checks/Reactions.png":"checks/reactions-"+size+".png",ImageFormat.Png);
                Assert(true,"all stickers and faces visible at "+size+" px");
                if(size!=320)continue;
                Action<Graphics,Reaction,double> draw=(ctx,mood,t)=>art.Draw(ctx,size,1.2,Activity.Coffee,1.5,Activity.Coffee,"这杯给你",Color.Transparent,mood,t);
                draw(g,Reaction.None,1.0);
                art.ShowFaces=false;draw(h,Reaction.Coffee,1.0);
                Assert(Changed(a,b,0,160)>0 && Changed(a,b,160,320)==0,"sticker only");
                draw(h,Reaction.Coffee,3.15);
                Assert(Changed(a,b,0,320)==0,"sticker fades out");
                art.ShowFaces=true;art.ShowStickers=false;draw(h,Reaction.Coffee,1.0);
                Assert(Changed(a,b,0,160)==0 && Changed(a,b,160,320)>0,"kaomoji only");
                art.ShowFaces=false;draw(h,Reaction.Coffee,1.0);
                Assert(Changed(a,b,0,320)==0,"both disabled");
                art.ShowStickers=art.ShowFaces=true;
                art.Reminder=3;draw(g,Reaction.None,1.0);draw(h,Reaction.Coffee,1.0);
                Assert(Changed(a,b,0,320)==0,"schedule unaffected");
                art.Reminder=-1;
            }
        }
        static void Movie(Art art) {
            const int n=320;
            using(var b=new Bitmap(n,n,PixelFormat.Format32bppPArgb))
            using(var g=Graphics.FromImage(b))
            using(var f=new BinaryWriter(File.Create("checks/FlaskPaw.gif"))){
                var colors=new Dictionary<int,int>();
                Action<int> draw=i=>{
                    int[] seq={1,6,7,8,2,3,10,9};int k=i/48;Activity mode=(Activity)seq[k];
                    art.Reminder=k==6?3:-1;
                    art.Draw(g,n,i*.04,mode,(i%48)*(k==1?.079:k==2?.064:.04),(Activity)seq[(k+7)%8],k==6?"组会 · 10 分钟后":titles[(int)mode],paper,Reactions.Interactive(mode),(i%48)*.064);
                    g.Flush();
                };
                int[] pixels=new int[n*n];
                Action read=()=>{
                    var data=b.LockBits(new Rectangle(0,0,n,n),ImageLockMode.ReadOnly,b.PixelFormat);
                    Marshal.Copy(data.Scan0,pixels,0,pixels.Length);b.UnlockBits(data);
                };
                for(int i=0;i<384;i+=9){
                    draw(i);read();
                    foreach(int col in pixels){
                        int id=col & 0xFCFCFC;
                        int num; colors.TryGetValue(id,out num);colors[id]=num+1;
                    }
                }
                var pal=new List<int>{paper.ToArgb()&0xffffff};
                var keys=new List<int>(colors.Keys);
                keys.Sort((a,c)=>colors[c].CompareTo(colors[a]));
                for(int cut=29;pal.Count<256&&cut>=2;cut-=3){
                    foreach(int col in keys) {
                        int best=Int32.MaxValue;
                        foreach(int c in pal){best=Math.Min(best,Dist(c,col));if(best<cut*cut)break;}
                        if(best>=cut*cut)pal.Add(col);
                        if(pal.Count==256)break;
                    }
                }
                while(pal.Count<256)pal.Add(0);
                var lookup=new Dictionary<int,byte>();
                using(var gifFrame=new Bitmap(n,n,PixelFormat.Format8bppIndexed)){
                    ColorPalette cp=gifFrame.Palette;
                    for(int j=0;j<256;j++) cp.Entries[j]=Color.FromArgb(pal[j]|unchecked((int)0xff000000));
                    gifFrame.Palette=cp;
                    byte[] dst=new byte[n*n];
                    f.Write(System.Text.Encoding.ASCII.GetBytes("GIF89a"));
                    f.Write((short)n);f.Write((short)n);f.Write((byte)247);f.Write((short)0);
                    foreach(int c in pal){f.Write((byte)(c>>16));f.Write((byte)(c>>8));f.Write((byte)c);}
                    f.Write(new byte[]{33,255,11});f.Write(System.Text.Encoding.ASCII.GetBytes("NETSCAPE2.0"));f.Write(new byte[]{3,1,0,0,0});
                    for(int i=0;i<384;i++) {
                        draw(i);read();
                        for(int p=0;p<dst.Length;p++){
                            int c=pixels[p]&0xffffff;
                            byte v;
                            if(!lookup.TryGetValue(c,out v)){
                                int best=Int32.MaxValue;
                                for(int j=0;j<256;j++){int d=Dist(pal[j],c);if(d<best){best=d;v=(byte)j;}}
                                lookup[c]=v;
                            }dst[p]=v;
                        }
                        var data=gifFrame.LockBits(new Rectangle(0,0,n,n),ImageLockMode.WriteOnly,gifFrame.PixelFormat);
                        Marshal.Copy(dst,0,data.Scan0,dst.Length);gifFrame.UnlockBits(data);
                        using(var ms=new MemoryStream()){
                            gifFrame.Save(ms,ImageFormat.Gif);byte[] bytes=ms.ToArray();
                            int start=13+((bytes[10]&128)==0?0:3*(2<<(bytes[10]&7)));
                            while(bytes[start]==33){start+=2;while(bytes[start]>0)start+=1+bytes[start];start++;}
                            if(bytes[start]!=44)throw new Exception("GIF");
                            f.Write(new byte[]{33,249,4,4,4,0,0,0});f.Write(bytes,start,bytes.Length-1-start);
                        }
                    }
                    f.Write((byte)59);
                }
            }
        }
        static int Dist(int a,int b){int r=(a>>16)-(b>>16),g=(a>>8&255)-(b>>8&255),x=(a&255)-(b&255);return r*r+g*g+x*x;}
    }
}
