using System;
using System.Drawing;
using System.Reflection;

class Scene {
 public double x=0,y=.62,a,t,v,w,turn,clearance=10;
 public bool hidden;
 public string mode="Старт";
 public double Target=2.4, YTarget, speed=.45;
 public int kind,dx,dy;
 public System.Collections.Generic.List<PointF> trail=new System.Collections.Generic.List<PointF>();
 public PointF[] path;
 int segment=1,rest;
 public bool Done {get{return rest>=35 && (mode=="Слежение" || mode=="Объезд");}}
 public Scene(int route=0){
  kind=route;
  if(kind==5||kind==7){path=new PointF[0];return;}
  if(kind==1)Place(4.5,1.38, 5.57,4.7, 1,10.05, -2.95,3.8);
  if(kind==2)Place(5,1.45, 7.16,.05, -2.0,4.95, -2.22,-.25);
  if(kind==3)Place(5.55,1.02, 8.7,.79, 12,3.76, 14,-1.4);
  if(kind==4)Place(4.6,2.4, 8.2,2.25, 12,4.75, 14,-1.25);
  if(kind==6)Place(7.5,-.62, 10.4,.72, 13,-2.16, 4.65,.05);
  path=new PointF[601];
  for(int j=0;j<=600;j++){
   double u=j/600.0,q=u*2*Math.PI,X=2.4+12.6*u,Y=0;
   if(kind==1){X=2.4+4*Math.Sin(q);Y=4-4*Math.Cos(q);}
   if(kind==2){X=2.4+6*Math.Sin(q);Y=3*Math.Sin(2*q);}
   if(kind==3){double z=4*u; Y=1.6*(1-Math.Abs(z%2-1));}
   if(kind==4)Y=12*u*(1-u);
   if(kind==6)Y=-1.85*Math.Max(0,1-Math.Abs(X-4.65)/2.25);
   path[j]=new PointF((float)X,(float)Y);
  }
  if(kind==2){a=Math.PI/4;x=2.4-2.4*Math.Cos(a);y=-2.4*Math.Sin(a);}


 }
 void Walk(){
  double step=.1*speed;
  if(kind==5||kind==7){
   double scale=step/Math.Max(1,Math.Sqrt(dx*dx+dy*dy));
   double X=Target+dx*scale,Y=YTarget+dy*scale;
   if(X< -2||X>16||Math.Abs(Y)>5)return;
   for(int i=0;i<4;i++){
    double p=X-objects[i,0],q=Y-objects[i,1];
    if(p*p+q*q<Math.Pow(objects[i,2]+.25,2))return;
   }
   if((X-x)*(X-x)+(Y-y)*(Y-y)<.64)return;
   Target=X; YTarget=Y; return;
  }
  if(segment==path.Length){rest++;return;}
  while(step>0 && segment<path.Length){
   double p=path[segment].X-Target,q=path[segment].Y-YTarget,d=Math.Sqrt(p*p+q*q);
   if(d<=step){Target=path[segment].X;YTarget=path[segment++].Y;step-=d;}
   else{Target+=step*p/d;YTarget+=step*q/d;break;}
  }
 }
 public double Gap {get{return Math.Sqrt((Target-x)*(Target-x)+(YTarget-y)*(YTarget-y));}}
 public double[,] objects={{4,.68,.23,.62},{7,-.72,.34,3.45},{10.25,2.05,1.65,1.45},{13.6,-1.72,.96,1.65}};
 void Place(params double[] points){
  for(int i=0;i<4;i++){objects[i,0]=points[2*i];objects[i,1]=points[2*i+1];}
 }
 static Bitmap atlas=new Bitmap(Assembly.GetExecutingAssembly().GetManifestResourceStream("objects"));
 static Rectangle[] tiles={new Rectangle(110,16,410,595),new Rectangle(650,8,580,615),new Rectangle(4,828,618,264),new Rectangle(640,797,603,313)};
 public static void Sprite(Graphics g,int id,Rectangle dest){
  g.DrawImage(atlas,dest,tiles[id],GraphicsUnit.Pixel);
 }
 static Bitmap person=new Bitmap(Assembly.GetExecutingAssembly().GetManifestResourceStream("person"));
 double D(double X,double Y){return (X-x)*Math.Cos(a)+(Y-y)*Math.Sin(a);}
 double L(double X,double Y){return (Y-y)*Math.Cos(a)-(X-x)*Math.Sin(a);}
 bool barrier;
 public Bitmap Camera(){
  if(kind==7 && !barrier && t>=.59){
   objects[3,0]=1.36; objects[3,1]=.31; objects[3,2]=.57; barrier=true;
  }
  var img=new Bitmap(416,416);
  using(var g=Graphics.FromImage(img)){
   g.Clear(Color.FromArgb(114,114,114));
   g.SetClip(new Rectangle(0,91,416,234));
   g.FillRectangle(Brushes.LightBlue,0,91,416,117);
   g.FillRectangle(Brushes.DarkSeaGreen,0,208,416,117);
   int[] ids={0,1,2,3,4};
   Func<int,double> depth=i=>i==4?D(Target,YTarget):D(objects[i,0],objects[i,1]);
   Array.Sort(ids,(i,j)=>depth(j).CompareTo(depth(i)));
   foreach(int i in ids){
    double d=depth(i);
    if(d<.15)continue;
    double k=195/d,l=i==4?L(Target,YTarget):L(objects[i,0],objects[i,1]);
    int u=(int)(208-l*k),b=(int)(208+.9*k),r=(int)((i==4?.9*person.Width/person.Height:objects[i,2])*k),h=(int)((i==4?1.8:objects[i,3])*k);
    if(r<1)continue;
    if(i==4){if(!hidden)g.DrawImage(person,u-r,b-h,2*r,h);}
    else{
     if(i==1)r=(int)(1.52*k);
     if(u+r>=0&&u-r<416)Sprite(g,i,new Rectangle(u-r,b-h,2*r,h));
    }
   }
  }
  return img;
 }
 public double aimX,aimY;
 public bool steering;
 double tx,ty,ux,uy;
 int missing=100,locked=-1,side;
 public int passes,recovered;
 static double Norm(double a,double b){return Math.Sqrt(a*a+b*b);}
 static double Wrap(double angle){return Math.Atan2(Math.Sin(angle),Math.Cos(angle));}
 static double Clip(double z,double m){return Math.Max(-m,Math.Min(m,z));}
 // Nearest expanded obstacle intersecting the segment to the visual estimate.
 int Block(double X,double Y){
  double A=X-x,B=Y-y,len=Norm(A,B);
  if(len<.01)return -1;
  int hit=-1; double near=100;
  for(int i=0;i<4;i++){
   double p=objects[i,0]-x,q=objects[i,1]-y;
   double along=(p*A+q*B)/len,offset=Math.Abs(p*B-q*A)/len;
   double R=objects[i,2]+(locked==i?.54:.43);
   if(along>0 && along<near && along<len+.12 && offset<R){
    near=along;hit=i;
   }
  }
  return hit;
 }
 public void Step(RectangleF box){
  if(mode=="Ошибка")return;
  steering=false;
  bool seen=!box.IsEmpty;
  if(seen){
   double d=Math.Min(8,338/Math.Max(1,box.Height));
   double l=(208-box.X-box.Width/2)*d/195;
   double X=x+d*Math.Cos(a)-l*Math.Sin(a),Y=y+d*Math.Sin(a)+l*Math.Cos(a);
   if(missing==0){
    ux=.8*ux+.2*Clip((X-tx)*10,.85);
    uy=.8*uy+.2*Clip((Y-ty)*10,.85);
   }else{if(missing<100)recovered++;ux=uy=0;}
   tx=X;ty=Y;missing=0;
  }else{
   missing++;
   if(missing<22){tx+=ux*.1;ty+=uy*.1;}
  }
  int id=Block(tx,ty);
  bool close=seen && box.Height>198 && box.Width>45;
  if(close)id=-1;
  bool covered=!seen && missing<45 && (id>=0 || locked>=0) && mode!="Поиск";
  if(!seen && !covered){
   v=0;locked=-1;
   if(mode!="Поиск" && mode!="Стоп"){mode="Стоп"; turn=0; w=0;}
   else if(turn>=2*Math.PI-1e-6){mode="Ошибка"; w=0;}
   else {mode="Поиск";w=Math.Min(.48,(2*Math.PI-turn)*10);turn+=w*.1;}
  }else{
   double dist=Norm(tx-x,ty-y);
   double desired=Math.Atan2(ty-y,tx-x);
   double heading=desired+(close?.04:.16);
   v=Math.Max(0,Math.Min(.97,1.12*(dist-1.94)));
   mode="Слежение";
   if(id>=0){
    double p=objects[id,0]-x,q=objects[id,1]-y;
    double bearing=Math.Atan2(q,p),range=Norm(p,q);
    if(locked!=id){
     side=Wrap(desired-bearing)>=0?1:-1;
     passes++;
    }
    double turnAngle=Math.Asin(Math.Min(1,(objects[id,2]+.40)/range));
    heading=bearing+side*turnAngle;
    steering=true;
    aimX=x+Math.Cos(heading)*Math.Min(1.6,range);
    aimY=y+Math.Sin(heading)*Math.Min(1.6,range);
    mode="Объезд";
    if(dist>1.55)v=Math.Max(v,.48);
    if(!seen)v=Math.Min(.54,v);
   }
   locked=id;
   double err=Wrap(heading-a);
   w=Clip(w+Clip(3*err-w,.36),1.45);
   v*=Math.Max(0,Math.Cos(err));
   if(close)v=0;
   if(!seen && missing==1)v=w=0;
  }
  // Check the swept disc before accepting any forward command.
  for(int i=0;i<4;i++){
   double p=objects[i,0]-x,q=objects[i,1]-y;
   double nx=p-.1*v*Math.Cos(a+.05*w),ny=q-.1*v*Math.Sin(a+.05*w);
   if(Norm(nx,ny)<objects[i,2]+.32 && Norm(nx,ny)<Norm(p,q))v=0;
  }
  double left=(v-.18*w)/.08,right=(v+.18*w)/.08;
  double ds=.004*(right+left),da=.008*(right-left)/.36;
  x+=ds*Math.Cos(a+da/2); y+=ds*Math.Sin(a+da/2); a+=da; t+=.1; Walk();
  if(v>.01)trail.Add(new PointF((float)x,(float)y));
  if(trail.Count>1000)trail.RemoveAt(0);
  for(int i=0;i<4;i++){
   double dx=objects[i,0]-x,dy=objects[i,1]-y;
   clearance=Math.Min(clearance,Math.Sqrt(dx*dx+dy*dy)-objects[i,2]-.29);
  }
 }
}








