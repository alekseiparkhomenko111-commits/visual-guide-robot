using System;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;
using System.Reflection;
using System.Runtime.InteropServices;
using P=System.IntPtr;

// Fixed YOLOv8n graph, 416 square, output [1,84,3549].
class Vision {
 [DllImport("onnxruntime.dll",ExactSpelling=true)]
 [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
 static extern P OrtGetApiBase();
 delegate P Api(uint ver);
 delegate P Env(int level,string name,out P e);
 delegate P Make(out P p);
 delegate P Set(P p,int n);
 delegate P Load(P env,byte[] buf,P len,P opts,out P session);
 delegate P Memory(int a,int b,out P m);
 delegate P Tensor(P mem,P data,P bytes,long[] shape,P dims,int type,out P tensor);
 delegate P Run(P session,P options,ref P names,ref P inputs,P count,ref P outputs,P n,out P result);
 delegate P Data(P tensor,out P data);
 delegate P Msg(P error);
 delegate void Drop(P ptr);
 P api,session,input,env,mem;
 P name=Marshal.StringToHGlobalAnsi("images"),output=Marshal.StringToHGlobalAnsi("output0");
 const int N=416*416,K=3549;
 float[] pixels=new float[N*3], boxes=new float[K*5];
 GCHandle pin;
 T Fn<T>(int index) where T:class {
  return Marshal.GetDelegateForFunctionPointer(Marshal.ReadIntPtr(api,index*P.Size),typeof(T)) as T;
 }
 void Check(P err){
  if(err!=P.Zero) throw new Exception(Marshal.PtrToStringAnsi(Fn<Msg>(2)(err)));
 }
 public Vision(){
  api=OrtGetApiBase();
  api=Fn<Api>(0)(12);
  if(api==P.Zero)throw new Exception("Требуется ONNX Runtime API 12.");
  Check(Fn<Env>(3)(3,"Guide",out env));
  P opts;
  Check(Fn<Make>(10)(out opts));
  Check(Fn<Set>(24)(opts,2));
  using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("model"))
  using(var reader=new BinaryReader(stream)){
   byte[] buf=reader.ReadBytes((int)stream.Length);
   Check(Fn<Load>(8)(env,buf,(P)buf.Length,opts,out session));
  }
  Fn<Drop>(100)(opts);
  Check(Fn<Memory>(69)(1,0,out mem));
  pin=GCHandle.Alloc(pixels,GCHandleType.Pinned);
  Check(Fn<Tensor>(49)(mem,pin.AddrOfPinnedObject(),(P)(N*12),new long[]{1,3,416,416},(P)4,1,out input));
 }
 public unsafe RectangleF Find(Bitmap image,out float score){
  var data=image.LockBits(new Rectangle(0,0,416,416),ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb);
  try{
   for(int y=0;y<416;y++){
    byte* p=(byte*)data.Scan0+y*data.Stride;
    for(int x=0;x<416;x++,p+=4){
     int i=y*416+x;
     pixels[i]=p[2]/255f; pixels[N+i]=p[1]/255f; pixels[2*N+i]=p[0]/255f;
    }
   }
  }finally{image.UnlockBits(data);}
  P result,ptr;
  Check(Fn<Run>(9)(session,P.Zero,ref name,ref input,(P)1,ref output,(P)1,out result));
  try{
   Check(Fn<Data>(51)(result,out ptr));
   Marshal.Copy(ptr,boxes,0,boxes.Length);
  }finally{Fn<Drop>(96)(result);}
  score=.5f; int j=-1;
  for(int i=0;i<K;i++) if(boxes[4*K+i]>score){score=boxes[4*K+i];j=i;}
  if(j<0)return RectangleF.Empty;
  float w=boxes[2*K+j],h=boxes[3*K+j];
  return new RectangleF(boxes[j]-w/2,boxes[K+j]-h/2,w,h);
 }
}
