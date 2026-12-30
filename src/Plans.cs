using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace FlaskPaw{
    sealed class Plan {
        public string Title;
        public DateTime At;
        public bool Weekly,Gradual;
        public int Last=-1;
        public DateTime Snooze;
        public override string ToString(){
            return (Weekly?"每周"+("日一二三四五六"[(int)At.DayOfWeek])+At.ToString(" HH:mm"):At.ToString("yyyy-MM-dd HH:mm"))+"   ·   "+Title+(Last==4&&!Weekly?"  (已提醒)":"");
        }
        public int Stage(DateTime now){
            // An explicit "10 minutes later" can extend the ordinary catch-up window.
            DateTime cutoff=At.AddMinutes(30);
            if(Snooze!=DateTime.MinValue && Snooze.AddMinutes(1)>cutoff)
                cutoff=Snooze.AddMinutes(1);
            if(now>cutoff){
                if(!Weekly)return -1;
                int weeks=(int)Math.Ceiling((now-At.AddMinutes(30)).TotalDays/7);
                At=At.AddDays(7*weeks);Last=-1;Snooze=DateTime.MinValue;
            }
            double m=(At-now).TotalMinutes;
            if(m>10080)return -1;
            if(m<=0)return 4;
            if(!Gradual)return -1;
            if(m<=10)return 3;
            if(m<=60)return 2;
            if(m<=1440)return 1;
            return Weekly?-1:0;
        }
        public string Message(DateTime now){
            int m=(int)Math.Ceiling((At-now).TotalMinutes);
            string suffix=m<=0?"到时间啦":m<60?m+" 分钟后":m<1440?((m+59)/60)+" 小时内":(At.Date-now.Date).Days+" 天后";
            return (Title.Length<=9?Title:Title.Substring(0,8)+"…")+" · "+suffix;
        }
    }
    sealed class Plans {
        public readonly List<Plan> Items=new List<Plan>();
        public readonly string Store;
        public bool Fault;
        public Plans(string dir){
            Store=Path.Combine(dir,"plans-v2.tsv");
            try{
                if(!File.Exists(Store))return;
                foreach(var line in File.ReadAllLines(Store)){
                    var fields=line.Split('\t');
                    var entry=new Plan{
                        Title=Encoding.UTF8.GetString(Convert.FromBase64String(fields[0])),
                        At=new DateTime(long.Parse(fields[1])),
                        Weekly=fields[2]=="1",Gradual=fields[3]=="1",
                        Last=int.Parse(fields[4]),Snooze=new DateTime(long.Parse(fields[5]))
                    };
                    Items.Add(entry);
                }
            }catch(Exception){Fault=true;}
        }
        public bool Save(){
            if(Fault)return false;
            try{
                Directory.CreateDirectory(Path.GetDirectoryName(Store));
                var lines=new List<string>();
                foreach(var e in Items)lines.Add(String.Join("\t",Convert.ToBase64String(Encoding.UTF8.GetBytes(e.Title)),e.At.Ticks.ToString(),e.Weekly?"1":"0",e.Gradual?"1":"0",e.Last.ToString(),e.Snooze.Ticks.ToString()));
                var tmp=Store+".tmp";
                File.WriteAllLines(tmp,lines.ToArray(),Encoding.UTF8);
                if(File.Exists(Store)) File.Replace(tmp,Store,null);
                else File.Move(tmp,Store);
                return true;
            }catch(Exception){return false;}
        }
        public Plan Pick(DateTime now){
            Plan picked=null;
            foreach(var p in Items){
                int stage=p.Stage(now);
                if(stage<0 || (p.Snooze!=DateTime.MinValue&&now<p.Snooze && (now<p.At || p.Last>=4)))continue;
                if(stage<=p.Last&&p.Snooze==DateTime.MinValue)continue;
                if(picked==null||p.At<picked.At)picked=p;
            }
            return picked;
        }
        public void Mark(Plan p,DateTime now,bool later){
            p.Last=p.Stage(now);
            p.Snooze=later?now.AddMinutes(10):DateTime.MinValue;
            Save();
        }

        public void Edit(Form parent){
            if(Fault){MessageBox.Show(parent,"日程文件读取失败，已保留原文件。\n"+Store);return;}
            using(var w=new Form{Text="小爪手记  ·  我的日程",ClientSize=new Size(500,525),BackColor=Color.FromArgb(244,249,249),TopMost=true,ShowInTaskbar=false,StartPosition=FormStartPosition.CenterScreen,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false,Font=new Font("Microsoft YaHei UI",10)}){
                var ink=Color.FromArgb(25,56,68);
                var mint=Color.FromArgb(14,113,109);
                w.ForeColor=ink;
                var header=new Label{Text="我替你记着",Font=new Font("Microsoft YaHei UI",16,FontStyle.Bold),ForeColor=mint,Left=22,Top=17,Width=210,Height=40};
                var add=new Button{Text="＋ 新日程",Left=355,Top=17,Width=121,Height=34};
                var list=new ListBox{Left=24,Top=65,Width=452,Height=142,IntegralHeight=false,BorderStyle=BorderStyle.FixedSingle};
                var label=new Label{Left=22,Top=222,Text="名称",AutoSize=true};
                var title=new TextBox{Left=95,Top=219,Width=380,MaxLength=22};
                var when=new Label{Left=22,Top=262,Text="首次时间",AutoSize=true};
                var date=new DateTimePicker{Left=95,Top=258,Width=229,Format=DateTimePickerFormat.Custom,CustomFormat="yyyy-MM-dd  ddd"};
                var time=new DateTimePicker{Left=338,Top=258,Width=137,Format=DateTimePickerFormat.Custom,CustomFormat="HH:mm",ShowUpDown=true};
                var weekly=new CheckBox{Left=24,Top=302,AutoSize=true,Text="每周同一天重复"};
                var gentle=new CheckBox{Left=219,Top=302,AutoSize=true,Text="临近时逐步提醒",Checked=true};
                var note=new Label{Left=23,Top=343,Width=455,Height=74,Font=new Font("Microsoft YaHei UI",9),ForeColor=Color.FromArgb(68,104,111)};
                var save=new Button{Text="保存日程",Left=339,Top=430,Width=136,Height=41,BackColor=mint,ForeColor=Color.White,FlatStyle=FlatStyle.Flat};
                var remove=new Button{Text="删除",Left=23,Top=430,Width=84,Height=41};
                var close=new Button{Text="完成",Left=239,Top=430,Width=89,Height=41,DialogResult=DialogResult.OK};
                var feedback=new Label{Left=22,Top=484,Width=458,Height=32,ForeColor=mint,Text="只保存在这台电脑。桌宠运行时才会提醒。"};
                w.Controls.AddRange(new Control[]{header,add,list,label,title,when,date,time,weekly,gentle,note,save,remove,close,feedback});
                Action tip=delegate{
                    note.Text=(gentle.Checked?"会在还剩"+(weekly.Checked?"":" 7 天、")+" 1 天、1 小时、10 分钟和到点时换动作。已错过的阶段只显示最近一次。":"只在到点时提醒。")+"\r\n按本机时间。轻点桌宠确认，右键可稍后提醒。";
                };
                weekly.CheckedChanged+=(s,e)=>tip();gentle.CheckedChanged+=(s,e)=>tip();
                Action clear=delegate{
                    list.ClearSelected();date.Value=time.Value=DateTime.Now.AddHours(1);
                    title.Text="";weekly.Checked=false;gentle.Checked=true;remove.Enabled=false;save.Text="添加日程";title.Focus();tip();
                };
                Action sync=delegate{
                    list.Items.Clear();Items.Sort((x,y)=>x.At.CompareTo(y.At));
                    foreach(var item in Items)list.Items.Add(item);
                    clear();
                };
                list.SelectedIndexChanged+=(s,e)=>{
                    var p=list.SelectedItem as Plan;if(p==null)return;
                    title.Text=p.Title;date.Value=time.Value=p.At;weekly.Checked=p.Weekly;gentle.Checked=p.Gradual;remove.Enabled=true;save.Text="保存修改";tip();
                };
                add.Click+=(s,e)=>clear();
                save.Click+=(s,e)=>{
                    DateTime at=date.Value.Date.AddHours(time.Value.Hour).AddMinutes(time.Value.Minute);
                    if(title.Text.Trim().Length==0||at<=DateTime.Now){feedback.Text="请填写名称，并选择将来的时间。";return;}
                    var p=new Plan{At=at,Title=title.Text.Trim(),Weekly=weekly.Checked,Gradual=gentle.Checked};
                    var prev=list.SelectedItem as Plan;
                    if(prev!=null)Items.Remove(prev);Items.Add(p);
                    if(!Save()){Items.Remove(p);if(prev!=null)Items.Add(prev);feedback.Text="无法保存，请检查目录写入权限。";return;}
                    sync();feedback.Text="已记好 · "+p.ToString();
                };
                remove.Click+=(s,e)=>{
                    var p=list.SelectedItem as Plan;
                    if(p==null||MessageBox.Show(w,"删除「"+p.Title+"」？","小爪手记",MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
                    Items.Remove(p);if(!Save()){Items.Add(p);feedback.Text="无法保存删除操作。";return;}
                    sync();feedback.Text="已删除。";
                };
                sync();w.ShowDialog(parent);
            }
        }
    }
}
