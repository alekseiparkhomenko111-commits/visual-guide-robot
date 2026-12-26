using System;
using System.Drawing;
using System.Windows.Forms;
using System.Threading;
using System.Drawing.Drawing2D;

class Guide : Form {
 volatile bool stop,hide,reset,pause;
 volatile int route,pace=45,keys;
 readonly string[] names={"Прямая","Круг","Восьмёрка","Ломаная","Парабола","Вручную","Стена","Заслон"};
 void SelectRoute(int i){route=i;keys=0;hide=pause=false;reset=true;Invalidate();}
 static int Direction(Keys key){
  switch(key){
   case Keys.W:case Keys.Up:return 1;
   case Keys.S:case Keys.Down:return 2;
   case Keys.A:case Keys.Left:return 4;
   case Keys.D:case Keys.Right:return 8;
  }
  return 0;
 }
 void Speed(int delta){pace=Math.Max(20,Math.Min(65,pace+delta));Invalidate();}
 Bitmap frame;
 string info="Загрузка модели…";
 [STAThread] static void Main(){
  Application.EnableVisualStyles();
  Application.Run(new Guide());
 }
 Guide(){
  Text="Робот-поводырь · Объезд препятствий";
  ClientSize=new Size(960,740);
  MinimumSize=new Size(760,510);
  StartPosition=FormStartPosition.CenterScreen;
  DoubleBuffered=true;
  BackColor=Color.FromArgb(19,31,43);
  KeyPreview=true;
  KeyDown+=(s,e)=>{
   if(e.KeyCode==Keys.Escape||e.KeyCode==Keys.Q) Close();
   if(e.KeyCode==Keys.H)hide=!hide;
   if(e.KeyCode==Keys.R)SelectRoute(route);
   int n=(int)e.KeyCode-(int)Keys.D1;
   if(n>=0 && n<8)SelectRoute(n);
   if(e.KeyCode==Keys.Oemplus||e.KeyCode==Keys.Add)Speed(5);
   if(e.KeyCode==Keys.OemMinus||e.KeyCode==Keys.Subtract)Speed(-5);
   keys|=Direction(e.KeyCode);
   if(e.KeyCode==Keys.Space){pause=!pause;Invalidate();}
  };
  KeyUp+=(s,e)=>keys&=~Direction(e.KeyCode);
  Deactivate+=(s,e)=>keys=0;
  MouseClick+=(s,e)=>{
   float k=Math.Min(ClientSize.Width/960f,ClientSize.Height/740f);
   float X=(e.X-(ClientSize.Width-960*k)/2)/k,Y=(e.Y-(ClientSize.Height-740*k)/2)/k;
   if(Y>=438 && Y<=478 && X>=24 && X<936)SelectRoute((int)((X-24)/114));
   if(Y>=545 && Y<=585){
    if(X>=690 && X<=736)Speed(-5);
    if(X>=879 && X<=925)Speed(5);
   }
   if(Y>=610 && Y<=650){
    if(X>=690 && X<=800){pause=!pause;Invalidate();}
    if(X>=810 && X<=928)SelectRoute(route);
   }
  };
  Shown+=(s,e)=>new Thread(Work){IsBackground=true}.Start();
 }
 protected override void OnFormClosing(FormClosingEventArgs e){
  stop=true;
  base.OnFormClosing(e);
 }
 protected override void OnPaint(PaintEventArgs e){
  var g=e.Graphics;
  float k=Math.Min(ClientSize.Width/960f,ClientSize.Height/740f);
  g.TranslateTransform((ClientSize.Width-960*k)/2,(ClientSize.Height-740*k)/2);
  g.ScaleTransform(k,k);
  if(frame!=null)g.DrawImage(frame,0,0,960,740);
  else LabelAt(g,info,35,100,16,Brushes.White);
  for(int i=0;i<8;i++){
   int u=24+114*i;
   g.FillRectangle(i==route?Brushes.Aquamarine:Brushes.DarkSlateGray,u,438,110,40);
   LabelAt(g,(i+1)+"  "+names[i],u+6,447,15,i==route?Brushes.Black:Brushes.White);
  }
  LabelAt(g,"Скорость человека",690,507,18,Brushes.LightSteelBlue);
  foreach(int u in new[]{690,879})g.FillRectangle(Brushes.DarkSlateGray,u,545,46,40);
  LabelAt(g,"−",703,547,24,Brushes.White);
  LabelAt(g,"+",892,547,24,Brushes.White);
  LabelAt(g,(pace/100.0).ToString("F2")+" м/с",760,552,19,Brushes.White);
  g.FillRectangle(Brushes.DarkSlateGray,690,610,110,40);
  g.FillRectangle(Brushes.DarkSlateGray,810,610,118,40);
  LabelAt(g,pause?"Продолжить":"Пауза",698,620,15,Brushes.White);
  LabelAt(g,"Сначала",834,620,15,Brushes.White);
  LabelAt(g,route==7?"Стена закроет обзор.\nЗатем идите на WASD.":route==5?"WASD или стрелки\nуправляют человеком":"1–8   Выбор маршрута\n+/−   Изменить скорость",690,672,16,Brushes.Aquamarine);
  if(pause)LabelAt(g,"ПАУЗА",790,22,14,Brushes.Gold);
 }
 static void LabelAt(Graphics g,string text,int x,int y,int size,Brush ink){
  using(var f=new Font("Segoe UI",size,FontStyle.Regular,GraphicsUnit.Pixel))
   g.DrawString(text,f,ink,x,y);
 }
 static Bitmap Draw(Scene s,Bitmap img,RectangleF box,float score){
  var panel=new Bitmap(960,740);
  using(var g=Graphics.FromImage(panel)){
   g.Clear(Color.FromArgb(19,31,43));
   g.SmoothingMode=SmoothingMode.AntiAlias;
   LabelAt(g,"Робот-поводырь    /    Камера и маршрут",24,14,21,Brushes.White);
   g.DrawImage(img,new Rectangle(24,56,640,360),0,91,416,234,GraphicsUnit.Pixel);
   if(!box.IsEmpty){
    float x=24+box.X/.65f,y=56+(box.Y-91)/.65f;
    using(var pen=new Pen(Color.SpringGreen,3))g.DrawRectangle(pen,x,y,box.Width/.65f,box.Height/.65f);
    float labelY=Math.Max(29,y-23);
    g.FillRectangle(Brushes.DarkSlateGray,x,labelY,110,22);
    LabelAt(g,"Человек "+score.ToString("P0"),(int)x+2,(int)labelY,14,Brushes.White);
   }
   LabelAt(g,s.Done?"Финиш":s.mode,690,65,28,s.mode=="Ошибка"?Brushes.Salmon:Brushes.Aquamarine);
   LabelAt(g,s.mode=="Ошибка"?"Цель не найдена":s.Done?"R — повторить маршрут":s.steering?(box.IsEmpty?"Цель за преградой":"Манёвр у препятствия"):"YOLOv8n   /   CPU",690,108,16,Brushes.LightSteelBlue);
   LabelAt(g,String.Format("Время         {0:F1} с\nРобот         {1:F2} м/с\nДистанция  {2:F2} м",s.t,s.v,s.Gap),690,158,18,Brushes.White);
   LabelAt(g,"H    Скрыть / показать\nR    Начать сначала\nПробел    Пауза\nEsc    Выход",690,293,17,Brushes.LightSteelBlue);
   g.FillRectangle(Brushes.DarkSlateGray,24,495,640,225);
   g.SetClip(new Rectangle(24,495,640,225));
   double scale=s.kind==0||s.kind==6?30:s.kind==1?16:s.kind==5||s.kind==7?17:19;
   double cx=s.kind==2?3:7,cy=s.kind==1?4.5:s.kind==3||s.kind==4?1.5:0;
   Func<double,double,PointF> map=(X,Y)=>new PointF((float)(344+(X-cx)*scale),(float)(607-(Y-cy)*scale));
   if(s.path.Length>0){
    using(var pen=new Pen(Color.LightSteelBlue,2)){
     pen.DashStyle=DashStyle.Dash;
     g.DrawLines(pen,Array.ConvertAll(s.path,p=>map(p.X,p.Y)));
    }
   }else{
    var edge=map(-2,5);
    g.DrawRectangle(Pens.LightSlateGray,edge.X,edge.Y,306,170);
   }
   if(s.trail.Count>1){
    using(var pen=new Pen(Color.Turquoise,2))
     g.DrawLines(pen,Array.ConvertAll(s.trail.ToArray(),p=>map(p.X,p.Y)));
   }
   for(int i=0;i<4;i++){
    PointF c=map(s.objects[i,0],s.objects[i,1]);
    float r=(float)(scale*s.objects[i,2]);
    using(var pen=new Pen(Color.FromArgb(145,255,190,106),1)){
     g.DrawEllipse(pen,c.X-r,c.Y-r,r*2,r*2);
    }
    int width=Math.Max(i==0?16:26,(int)(r*2));
    int height=(int)(width*new double[]{1.42,1.05,.44,.53}[i]);
    Scene.Sprite(g,i,new Rectangle((int)c.X-width/2,(int)c.Y-height/2,width,height));
   }
   if(s.steering){
    using(var pen=new Pen(Color.Orange,3)){
     pen.EndCap=LineCap.ArrowAnchor;
     g.DrawLine(pen,map(s.x,s.y),map(s.aimX,s.aimY));
    }
   }
   LabelAt(g,"●  Человек",36,501,14,Brushes.Gold);
   LabelAt(g,"■  Робот",36,522,14,Brushes.Aquamarine);
   PointF human=map(s.Target,s.YTarget),robot=map(s.x,s.y);
   if(!s.hidden)g.FillEllipse(Brushes.Gold,human.X-7,human.Y-7,14,14);
   g.TranslateTransform(robot.X,robot.Y);
   g.ScaleTransform(.72f,.72f);
   g.RotateTransform((float)(-s.a*180/Math.PI));
   g.FillRectangle(Brushes.Turquoise,-13,-9,26,18);
   foreach(int j in new[]{-12,9})g.FillRectangle(Brushes.Gray,-7,j,14,4);
   g.FillEllipse(Brushes.Black,-12,-3,6,6);
   g.FillRectangle(Brushes.White,9,-3,6,6);
  }
  return panel;
 }
 void Work(){
  try{
   var vision=new Vision();
   var s=new Scene();
   while(!stop){
    if(reset){reset=false;s=new Scene(route);}
    if(pause||s.mode=="Ошибка"||s.Done){Thread.Sleep(60);continue;}
    long start=Environment.TickCount;
    s.hidden=hide;
    int bits=keys;
    if(s.kind==7 && s.t<6)bits=0;
    s.dx=((bits&8)>>3)-((bits&4)>>2);
    s.dy=(bits&1)-((bits&2)>>1);
    s.speed=pace/100.0;
    using(var img=s.Camera()){
     float score;
     var box=vision.Find(img,out score);
     if(stop)return;
     s.Step(box);
     var next=Draw(s,img,box,score);
     Invoke((Action)(()=>{if(frame!=null)frame.Dispose();frame=next;Invalidate();}));
    }
    Thread.Sleep((int)Math.Max(1,Math.Min(100,100-(Environment.TickCount-start))));
   }
  }catch(Exception ex){
   if(!stop && IsHandleCreated){
    try{BeginInvoke((Action)(()=>{info="Ошибка запуска: "+ex.Message; if(frame!=null)frame.Dispose();frame=null;Invalidate();}));}
    catch(InvalidOperationException){}
   }
  }
 }
}






