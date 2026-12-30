using System;
using System.Drawing;
using System.Collections.Generic;
using System.Diagnostics;
using System.Windows.Forms;
using System.Runtime.InteropServices;

namespace FlaskPaw{
    sealed class TaskTarget:LogReader {
        public sealed class Entry{
            public int Pid;
            public string Name;
            public DateTime Started;
            public override string ToString(){return Name+"    ·    "+Pid+"    ·    "+Started.ToLocalTime().ToString("MM-dd HH:mm:ss");}
        }
        readonly Entry selected;
        bool ended;
        public TaskTarget(Entry row):base(row.Name+" #"+row.Pid){selected=row;}
        public override Reading Poll(){
            if(!ended)try {
                using(var p=Process.GetProcessById(selected.Pid)){
                    if(!p.HasExited && p.StartTime.ToUniversalTime()==selected.Started){
                        var elapsed=DateTime.UtcNow-selected.Started;
                        return new Reading(Activity.Running,"PID "+selected.Pid+" · "+Math.Max(0,(int)elapsed.TotalMinutes)+" min");
                    }
                }
            }catch(ArgumentException){}catch(InvalidOperationException){}
            catch(System.ComponentModel.Win32Exception){return new Reading(Activity.Missing,"无读取权限");}
            ended=true;
            return new Reading(Activity.Notes,"进程已退出");
        }

        public static TaskTarget Select(Form owner){
            using(var form=new Form{Text="选择一个本机进程",Size=new Size(490,445),
                    StartPosition=FormStartPosition.CenterScreen,ShowInTaskbar=false,TopMost=true,
                    Font=new Font("Microsoft YaHei UI",10),BackColor=Color.White,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false}){
                var label=new Label{Text="按进程名或 PID 筛选，例如 python、pycharm64",AutoSize=true,Location=new Point(18,16)};
                var input=new TextBox{Left=20,Top=49,Width=430};
                var list=new ListBox{Left=20,Top=112,Width=430,Height=233,IntegralHeight=false};
                var hint=new Label{Text="进程名                  PID                  启动时间",Left=18,Top=84,AutoSize=true,ForeColor=Color.DimGray};
                var accept=new Button{Text="跟随进程",Left=333,Top=358,Width=116,Height=35,DialogResult=DialogResult.OK};
                var refresh=new Button{Text="刷新列表",Left=20,Top=358,Width=106,Height=35};
                form.Controls.AddRange(new Control[]{label,input,list,accept,hint,refresh});
                form.AcceptButton=accept;
                var rows=new List<Entry>();
                Action filter=delegate{
                    list.BeginUpdate();list.Items.Clear();
                    foreach(var item in rows)if(item.Name.IndexOf(input.Text.Trim(),StringComparison.OrdinalIgnoreCase)>=0 || item.Pid.ToString().Contains(input.Text.Trim()))list.Items.Add(item);
                    if(list.Items.Count>0)list.SelectedIndex=0;
                    accept.Enabled=list.Items.Count!=0;list.EndUpdate();
                };
                Action collect=delegate{
                    rows.Clear();
                    using(var here=Process.GetCurrentProcess()){
                        foreach(var p in Process.GetProcesses())using(p){
                            try{
                                if(p.Id!=here.Id&&p.SessionId==here.SessionId)
                                    rows.Add(new Entry{Pid=p.Id,Name=p.ProcessName,Started=p.StartTime.ToUniversalTime()});
                            }catch(InvalidOperationException){}catch(System.ComponentModel.Win32Exception){}catch(NotSupportedException){}
                        }
                    }
                    rows.Sort((a,b)=>b.Started.CompareTo(a.Started));filter();
                };
                input.TextChanged+=(s,e)=>filter();
                refresh.Click+=(s,e)=>collect();
                list.DoubleClick+=(s,e)=>{if(list.SelectedItem!=null)form.DialogResult=DialogResult.OK;};
                collect();
                if(form.ShowDialog(owner)==DialogResult.OK && list.SelectedItem!=null)return new TaskTarget((Entry)list.SelectedItem);
            }return null;
        }
    }

    sealed class Routine {
        [StructLayout(LayoutKind.Sequential)]struct LastInput{public uint size,time;}
        [DllImport("user32.dll")]static extern bool GetLastInputInfo(ref LastInput data);
        public static int IdleSeconds(){
            LastInput info=new LastInput{size=8};
            return GetLastInputInfo(ref info)?(int)(unchecked((uint)Environment.TickCount-info.time)/1000):0;
        }
        public double Used;
        DateTime coffee,lunch,sleep;
        public int Choose(DateTime now,double elapsed,int idle,bool allowed){
            if(idle>=300||elapsed>300){Used=0;return -1;}
            if(idle<60 && elapsed>=0 && elapsed<=5)Used+=elapsed;
            if(!allowed||idle>=60)return -1;
            int minutes=now.Hour*60+now.Minute;
            if(minutes>=300&&minutes<660&&coffee!=now.Date){coffee=now.Date;return 6;}
            if(minutes>=690&&minutes<810&&lunch!=now.Date){lunch=now.Date;return 7;}
            if(Used>=3600){Used=0;return 8;}
            if((minutes>=1290||minutes<120)&&sleep!=now.AddHours(-3).Date){sleep=now.AddHours(-3).Date;return 9;}
            return -1;
        }
    }
}
