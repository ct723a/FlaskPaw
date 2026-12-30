// Linux desktop companion. Build with tools/linux.sh and the shared WebP frames.
#include <gtk/gtk.h>
#include <webp/decode.h>
#include <algorithm>
#include <cmath>
#include <cstdint>
#include <cstring>
#include <ctime>
#include <fstream>
#include <sstream>
#include <string>
#include <sys/stat.h>
#include <vector>
using std::string;
extern "C" {
extern const uint8_t _binary_poses_bin_start[], _binary_poses_bin_end[];
}
namespace {
constexpr int Count=24;
enum Pose { Idle, Test, Note, Win, Error, Cup, Food, Stretch, Sleep, Hug };
struct Slice {const uint8_t *data; uint32_t size;};
Slice frames[10*Count];
GdkPixbuf *cache[Count]={};
GtkWidget *win;
int cached=-1,pose=Idle,frame=0,action=0,draws=0;
bool dragging=false,pressed=false,testing=false,zh=false,follow=true,opaque=false;
double downX,downY,started=0,until=0,lastPoll=-1,lastBreak=0;
time_t deadline=0;
string title,caption,statusFile,planFile,lastStatus;
const char *tr(const char *cn,const char *en){return zh?cn:en;}
double now(){return g_get_monotonic_time()/1e6;}
bool load(){
    const uint8_t *p=_binary_poses_bin_start,*end=_binary_poses_bin_end;
    for(auto &f:frames){
        if(end-p<4)return false;
        uint32_t n; memcpy(&n,p,4);p+=4;
        int w,h;
        if(n>size_t(end-p)||!WebPGetInfo(p,n,&w,&h)||w!=320||h!=320)return false;
        f={p,n};p+=n;
    }
    return p==end;
}
void clearCache(){
    for(auto &b:cache)if(b){g_object_unref(b);b=nullptr;}
}
GdkPixbuf *sprite(int row,int i){
    if(cached!=row){clearCache();cached=row;}
    auto &b=cache[i];
    if(!b){
        auto f=frames[row*Count+i];
        b=gdk_pixbuf_new(GDK_COLORSPACE_RGB,TRUE,8,320,320);
        if(!WebPDecodeRGBAInto(f.data,f.size,gdk_pixbuf_get_pixels(b),320*320*4,320*4))
            g_error("Unable to decode frame");
    }
    return b;
}
void show(int next,const string &text,double duration){
    if(next==pose&&caption==text&&duration==0&&until==0)return;
    if(next!=pose||duration>0){started=now();frame=0;}
    pose=next;caption=text;until=duration>0?now()+duration:0;
    gtk_widget_queue_draw(win);
}
// Pass clicks through the transparent area, even on a composited X11 desktop.
void updateHitArea(GtkWidget *widget,int size){
    static int lastSize=-1,lastPose=-1;
    if(opaque||testing||(lastSize==size&&lastPose==pose))return;
    auto b=sprite(pose,0);
    auto pixels=gdk_pixbuf_get_pixels(b);
    auto region=cairo_region_create();
    for(int y=0;y<286;y+=3){
        auto p=pixels+y*gdk_pixbuf_get_rowstride(b);
        int left=320,right=-1;
        for(int x=0;x<320;++x)if(p[4*x+3]>30){left=std::min(left,x);right=x;}
        if(right>=left){
            cairo_rectangle_int_t rect{(left-5)*size/320,(y-2)*size/320,
                                       (right-left+10)*size/320,7*size/320};
            cairo_region_union_rectangle(region,&rect);
        }
    }
    gtk_widget_input_shape_combine_region(widget,region);cairo_region_destroy(region);
    lastSize=size;lastPose=pose;
}
gboolean paint(GtkWidget *widget,cairo_t *cr,gpointer){
    ++draws;
    cairo_set_operator(cr,CAIRO_OPERATOR_SOURCE);
    cairo_set_source_rgba(cr,.91,.96,.95,opaque?1:0); cairo_paint(cr);
    cairo_set_operator(cr,CAIRO_OPERATOR_OVER);
    double side=gtk_widget_get_allocated_width(widget);
    updateHitArea(widget,int(side));
    cairo_scale(cr,side/320.,side/320.);
    gdk_cairo_set_source_pixbuf(cr,sprite(pose,frame),0,0);cairo_paint(cr);
    if(!caption.empty()){
        auto layout=pango_cairo_create_layout(cr);
        auto font=pango_font_description_from_string("Sans Bold 12");
        pango_layout_set_font_description(layout,font);pango_font_description_free(font);
        pango_layout_set_text(layout,caption.c_str(),-1);
        pango_layout_set_width(layout,304*PANGO_SCALE);
        pango_layout_set_alignment(layout,PANGO_ALIGN_CENTER);
        pango_layout_set_ellipsize(layout,PANGO_ELLIPSIZE_END);
        cairo_move_to(cr,8,287);pango_cairo_layout_path(cr,layout);
        cairo_set_line_join(cr,CAIRO_LINE_JOIN_ROUND);cairo_set_line_width(cr,3);
        cairo_set_source_rgba(cr,.97,1,.99,.95);cairo_stroke_preserve(cr);
        cairo_set_source_rgb(cr,.09,.32,.36);cairo_fill(cr);g_object_unref(layout);
    }
    return FALSE;
}
void touch(bool head){
    if(head){show(Hug,tr("再摸一下？ (づ•ω•)づ","One more pat? (^w^)"),4);return;}
    switch(action++%5){
        case 0:show(Cup,tr("这杯给你 (^▽^)","Coffee for you!"),5);break;
        case 1:show(Food,tr("先嗦两口","Noodle break!"),5);break;
        case 2:show(Stretch,tr("伸个懒腰吧","Time to stretch"),4);break;
        case 3:show(Sleep,tr("我眯五分钟 (-_-)zZ","Five more minutes..."),4);break;
        default:show(Win,tr("给你打气！","You've got this!"),3);
    }
}
void savePlan(){
    string data=std::to_string(deadline)+"\n"+title+"\n";
    if(!g_file_set_contents(planFile.c_str(),data.data(),data.size(),nullptr))
        show(Error,tr("无法保存提醒","Could not save reminder"),4);
}
void editPlan(){
    auto dialog=gtk_dialog_new_with_buttons(tr("小爪手记","Reminder"),GTK_WINDOW(win),GTK_DIALOG_MODAL,
        tr("取消","Cancel"),GTK_RESPONSE_CANCEL,tr("清除","Clear"),GTK_RESPONSE_REJECT,
        tr("保存","Save"),GTK_RESPONSE_ACCEPT,nullptr);
    auto box=gtk_dialog_get_content_area(GTK_DIALOG(dialog));
    gtk_container_set_border_width(GTK_CONTAINER(box),16);
    gtk_box_set_spacing(GTK_BOX(box),10);
    auto name=gtk_entry_new(), date=gtk_entry_new();
    gtk_entry_set_max_length(GTK_ENTRY(name),42);
    gtk_entry_set_placeholder_text(GTK_ENTRY(name),tr("组会 / 答辩","Lab meeting"));
    gtk_entry_set_text(GTK_ENTRY(name),title.c_str());
    time_t t=deadline?deadline:time(nullptr)+3600;
    char s[32];strftime(s,sizeof s,"%Y-%m-%d %H:%M",localtime(&t));
    gtk_entry_set_text(GTK_ENTRY(date),s);
    auto help=gtk_label_new(tr("本地时间 · YYYY-MM-DD HH:MM","Local time · YYYY-MM-DD HH:MM"));
    for(auto *child:{name,date,help})gtk_box_pack_start(GTK_BOX(box),child,FALSE,FALSE,0);
    gtk_widget_show_all(dialog);
    while(true){
        int reply=gtk_dialog_run(GTK_DIALOG(dialog));
        if(reply==GTK_RESPONSE_REJECT){deadline=0;title.clear();savePlan();break;}
        if(reply!=GTK_RESPONSE_ACCEPT)break;
        string value=gtk_entry_get_text(GTK_ENTRY(date)),text=gtk_entry_get_text(GTK_ENTRY(name));
        struct tm tm{};tm.tm_isdst=-1;
        char *end=strptime(value.c_str(),"%Y-%m-%d %H:%M",&tm);
        time_t when=mktime(&tm);strftime(s,sizeof s,"%Y-%m-%d %H:%M",&tm);
        if(!end||*end||value!=s||when<=time(nullptr)||text.empty()){
            gtk_label_set_text(GTK_LABEL(help),tr("请填写名称和未来时间","Enter a name and a future time"));continue;
        }
        title=text;deadline=when;savePlan();break;
    }
    gtk_widget_destroy(dialog);
}
void menu(GdkEventButton *e){
    auto popup=gtk_menu_new();
    auto add=[popup](const char *name,GCallback fn){
        auto item=gtk_menu_item_new_with_label(name);
        g_signal_connect(item,"activate",fn,nullptr);
        gtk_menu_shell_append(GTK_MENU_SHELL(popup),item);
    };
    add(tr("小爪手记 · 单次提醒","Set reminder"),G_CALLBACK(+[](GtkMenuItem*,gpointer){editPlan();}));
    add(follow?tr("暂停跟随 Python","Pause Python events"):tr("跟随 Python","Follow Python"),
        G_CALLBACK(+[](GtkMenuItem*,gpointer){follow=!follow;lastStatus.clear();show(Idle,"",0);}));
    add(tr("再来杯咖啡","Coffee"),G_CALLBACK(+[](GtkMenuItem*,gpointer){show(Cup,tr("这杯给你","Coffee for you!"),5);}));
    add(tr("跳一下","Jump"),G_CALLBACK(+[](GtkMenuItem*,gpointer){show(Win,"(^o^)/",3);}));
    add(tr("切换大小","Resize"),G_CALLBACK(+[](GtkMenuItem*,gpointer){
        int size=gtk_widget_get_allocated_width(win)>240?216:320;
        gtk_widget_set_size_request(win,size,size);gtk_window_resize(GTK_WINDOW(win),size,size);
    }));
    add(tr("退出小爪","Quit"),G_CALLBACK(+[](GtkMenuItem*,gpointer){gtk_main_quit();}));
    g_signal_connect_swapped(popup,"selection-done",G_CALLBACK(gtk_widget_destroy),popup);
    gtk_widget_show_all(popup);gtk_menu_popup_at_pointer(GTK_MENU(popup),(GdkEvent*)e);
}
bool number(const string &s){
    return !s.empty() && s.size()<12 && s.find_first_not_of("0123456789")==string::npos;
}
bool feed(time_t current){
    struct stat st{};
    if(!follow || stat(statusFile.c_str(),&st) || !S_ISREG(st.st_mode) || st.st_size>120)return false;
    double age=difftime(current,st.st_mtime);
    if(age < -5 || age>1800)return false;
    std::ifstream in(statusFile);string line;
    if(!std::getline(in,line)||line.size()>120)return false;
    std::istringstream ss(line);string version,kind,i,n,loss;
    if(!(ss>>version>>kind>>i>>n>>loss)||version!="paw2"||!number(i)||!number(n))return false;
    bool same=lastStatus==line;
    if(kind=="progress"){
        string text=i+(n=="0"?"":"/"+n);
        if(loss!="-" && loss.size()<12 && loss.find_first_not_of("0123456789.eE-+")==string::npos)
            text+=" · L "+loss;
        show(Note,text,0);
    }else if(kind=="start"||kind=="cell")show(Test,tr("这轮我陪你等","Working..."),0);
    else if((kind=="done"||kind=="cell_done")&&age<=8){
        if(!same)show(Win,tr("跑完啦！ (^o^)/","Done! (^o^)/"),0);
    }else if((kind=="error"||kind=="cell_error")&&age<=25)show(Error,tr("出错了，慢慢排查","Task error (T_T)"),0);
    else if(kind=="plot"&&age<=6)show(Note,tr("图已导出","Plot saved"),0);
    else if(kind=="stopped"&&age<=8)show(Idle,tr("已中断","Interrupted"),0);
    else return false;
    lastStatus=line;return true;
}
gboolean tick(gpointer){
    auto t=now();
    if(!testing && t-lastPoll>=.65){
        lastPoll=t;time_t current=time(nullptr);
        if(deadline && current>=deadline){
            if(current-deadline<=1800)show(Hug,title+" · "+tr("到时间啦","Time!"),20);
            deadline=0;title.clear();savePlan();
        }
        if(t>=until){
            if(!feed(current)){
                lastStatus.clear();
                if(t-lastBreak>=3600){lastBreak=t;show(Stretch,tr("起来走走吧","Stretch break"),6);}
                else show(Idle,"",0);
            }
        }else lastStatus.clear();
    }
    double elapsed=std::max(0.,t-started);
    double speed=pose==Win?1/.079:pose==Cup?4.8:pose==Food?24/3.3:10;
    int next=int(elapsed*speed);
    if(pose==Win)next=std::min(Count-1,next);
    else next%=Count;
    if(next!=frame){frame=next;gtk_widget_queue_draw(win);}
    return G_SOURCE_CONTINUE;
}
}
int main(int argc,char **argv){
    testing=argc==2 && !strcmp(argv[1],"--self-test");
    if(!load())return 1;
    if(!gtk_init_check(&argc,&argv)){g_printerr("A graphical desktop is required.\n");return 2;}
    win=testing?gtk_offscreen_window_new():gtk_window_new(GTK_WINDOW_TOPLEVEL);
    const char *lang=g_get_language_names()[0];
    zh=lang&&g_str_has_prefix(lang,"zh");
    auto screen=gtk_widget_get_screen(win);auto visual=gdk_screen_get_rgba_visual(screen);
    opaque=!visual||!gdk_screen_is_composited(screen);
    if(visual)gtk_widget_set_visual(win,visual);
    gtk_window_set_title(GTK_WINDOW(win),"FlaskPaw");
    gtk_window_set_decorated(GTK_WINDOW(win),FALSE);
    gtk_window_set_keep_above(GTK_WINDOW(win),TRUE);
    gtk_window_set_resizable(GTK_WINDOW(win),FALSE);
    gtk_widget_set_app_paintable(win,TRUE);
    gtk_widget_set_size_request(win,320,320);
    gtk_widget_add_events(win,GDK_BUTTON_PRESS_MASK|GDK_BUTTON_RELEASE_MASK|GDK_BUTTON1_MOTION_MASK);
    g_signal_connect(win,"draw",G_CALLBACK(paint),nullptr);
    g_signal_connect(win,"destroy",G_CALLBACK(gtk_main_quit),nullptr);
    g_signal_connect(win,"button-press-event",G_CALLBACK(+[](GtkWidget*,GdkEventButton*e,gpointer)->gboolean{
        if(e->button==3)menu(e);
        if(e->button==1){pressed=true;dragging=false;downX=e->x_root;downY=e->y_root;}
        return TRUE;
    }),nullptr);
    g_signal_connect(win,"motion-notify-event",G_CALLBACK(+[](GtkWidget*,GdkEventMotion *e,gpointer)->gboolean{
        if(pressed && !dragging && std::hypot(e->x_root-downX,e->y_root-downY)>4){
            dragging=true;
            gtk_window_begin_move_drag(GTK_WINDOW(win),1,e->x_root,e->y_root,e->time);
        }
        return TRUE;
    }),nullptr);
    g_signal_connect(win,"button-release-event",G_CALLBACK(+[](GtkWidget*,GdkEventButton*e,gpointer)->gboolean{
        if(pressed&&!dragging&&e->button==1)touch(e->y<.32*gtk_widget_get_allocated_height(win));
        pressed=false;return TRUE;
    }),nullptr);
    string root=string(g_get_user_data_dir())+"/FlaskPaw";
    statusFile=g_getenv("FLASKPAW_STATUS")?g_getenv("FLASKPAW_STATUS"):root+"/activity.tsv";
    planFile=root+"/reminder.txt";
    if(!testing){
        g_mkdir_with_parents(root.c_str(),0700);
        std::ifstream f(planFile); if(f>>deadline){f.ignore();std::getline(f,title);}
        auto mon=gdk_display_get_primary_monitor(gdk_display_get_default());
        if(mon){GdkRectangle r;gdk_monitor_get_workarea(mon,&r);gtk_window_move(GTK_WINDOW(win),r.x+r.width-330,r.y+r.height-330);}
    }
    started=lastBreak=now();
    gtk_widget_show_all(win);
    int result=0;
    if(testing){
        for(int row=0;row<10;row++)for(int i=0;i<Count;i++)sprite(row,i);
        touch(true);if(pose!=Hug)return 3;
        touch(false);if(pose!=Cup)return 4;
        if(g_getenv("FLASKPAW_STATUS")&&(!feed(time(nullptr))||caption!="3/8 · L 0.0001234"))return 5;
        g_timeout_add(700,[](gpointer)->gboolean{gtk_main_quit();return G_SOURCE_REMOVE;},nullptr);
    }
    g_timeout_add(40,tick,nullptr);gtk_main();
    if(testing){g_print("Decoded 240 frames, draws %d, pose %d, caption %s\n",draws,pose,caption.c_str());if(draws<2)result=6;}
    clearCache();return result;
}
