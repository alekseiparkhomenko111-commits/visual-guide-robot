using System;
class Routes{
 static int Main(){
  var vision=new Vision();
  foreach(int n in new[]{0,1,2,3,4,6}){
   var s=new Scene(n);s.speed=.65;
   double max=0;int misses=0;
   for(int i=0;i<900&&!s.Done&&s.mode!="Ошибка";i++){
    using(var img=s.Camera()){
     float score;var box=vision.Find(img,out score);
     if(box.IsEmpty)misses++;
     s.Step(box);max=Math.Max(max,s.Gap);
    }
   }
   Console.WriteLine("{0} done={1} gap={2:F2} clearance={3:F2} missed={4}",n+1,s.Done,max,s.clearance,misses);
   if(!s.Done||s.clearance<=0||s.passes==0)return 1;
  }
  var b=new Scene(7);
  for(int f=0;f<145;f++){
   if(f>=70)b.dx=1;
   using(var img=b.Camera()){
    float score;b.Step(vision.Find(img,out score));
   }
  }
  Console.WriteLine("Reacquired {0}, clearance {1:F3}",b.recovered,b.clearance);
  return b.recovered>0 && b.clearance>0 && b.mode=="Слежение"?0:1;
 }
}

