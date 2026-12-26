import sys
from pathlib import Path
from rclpy.executors import ExternalShutdownException

STOP = Path(__file__).with_name('.guide-stop')
WINDOW = 'Visual guide'

def closed():
    try:
        return cv.getWindowProperty(WINDOW, cv.WND_PROP_VISIBLE) < 1
    except cv.error:
        return True

def exit_requested(delay):
    key = cv.waitKey(delay) & 255
    return key in (27, 81, 113) or closed() or STOP.exists(), key
import time
import rclpy
from sensor_msgs.msg import Image
from geometry_msgs.msg import Twist
from std_msgs.msg import String
from ultralytics import YOLO
from guide import World, Pilot, DT, cv, np, hypot

def main():
    test = '--test' in sys.argv
    if not test: STOP.unlink(missing_ok=True)
    model = YOLO('yolov8n.pt')
    rclpy.init()
    node = rclpy.create_node('visual_guide')
    camera = node.create_publisher(Image,'/camera/image_raw',1)
    velocity = node.create_publisher(Twist,'/cmd_vel',1)
    status = node.create_publisher(String,'/guide/status',1)
    inbox = []
    node.create_subscription(Image,'/camera/image_raw',inbox.append,1)
    world,pilot = World(),Pilot()
    states = set()
    gaps = []
    shown = False
    deadline = time.monotonic() + 180
    try:
        while rclpy.ok():
            start = time.monotonic()
            if not test:
                if STOP.exists() or start >= deadline or (shown and closed()):
                    break
            msg = Image(height=360,width=640,encoding='rgb8',step=1920)
            msg.header.stamp = node.get_clock().now().to_msg()
            msg.data = cv.cvtColor(world.camera(),cv.COLOR_BGR2RGB).tobytes()
            camera.publish(msg)
            rclpy.spin_once(node,timeout_sec=.15)
            if not inbox:
                velocity.publish(Twist())
                if shown and exit_requested(1)[0]: break
                continue
            frame = inbox.pop()
            im = cv.cvtColor(np.frombuffer(frame.data,np.uint8).reshape(360,640,3),cv.COLOR_RGB2BGR)
            result = model(im,classes=[0],conf=.5,imgsz=416,verbose=False,device='cpu')[0]
            box = None
            for x,y,r,b,score,cls in result.boxes.data.tolist():
                if cls==0 and score>.5:
                    box = ((x+r)/2,b-y)
                    cv.rectangle(im,(int(x),int(y)),(int(r),int(b)),(60,240,100),2)
                    cv.putText(im,f'person {score:.2f}',(int(x),max(20,int(y)-6)),0,.55,(10,80,40),2)
                    break
            before = pilot.state
            v,w = pilot.command(box,world.sensor(),world.a)
            cmd = Twist()
            cmd.linear.x,cmd.angular.z = v,w
            velocity.publish(cmd)
            status.publish(String(data=pilot.state))
            if before!=pilot.state:
                print(round(world.t,1),pilot.state,round(world.x,2),round(world.y,2),flush=True)
                if pilot.state=='ERROR': node.get_logger().error('Target lost after 360 degrees')
            panel = world.dashboard(im,pilot.state,v,w)
            states.add(pilot.state)
            gaps.append(hypot(world.target()-world.x,world.y))
            world.move(cmd.linear.x,cmd.angular.z)
            if test:
                if len(gaps)==65: cv.imwrite('preview.jpg',panel)
                if len(gaps)==320 or pilot.state=='ERROR':
                    print('Gap max/final, clearance:',max(gaps),gaps[-1],world.clearance)
                    assert 'AVOID' in states and world.clearance>0 and max(gaps)<3.5 and gaps[-1]<2.3
                    break
            else:
                if STOP.exists() or (shown and closed()): break
                cv.imshow(WINDOW,panel)
                shown = True
                quit_now,key = exit_requested(max(1,int(1000*(DT-time.monotonic()+start))))
                if quit_now: break
                if key==104: world.hidden = not world.hidden
                if key==114:
                    world,pilot = World(),Pilot()
                elif world.t >= 32 and pilot.state=='FOLLOW':
                    break
                elif pilot.state=='ERROR':
                    for _ in range(40):
                        if exit_requested(50)[0]: break
                    break
    except (KeyboardInterrupt, ExternalShutdownException):
        pass
    finally:
        try:
            if node.context.ok():
                try:
                    velocity.publish(Twist())
                except Exception:
                    if node.context.ok(): raise
        finally:
            if shown: cv.destroyAllWindows()
            node.destroy_node()
            if rclpy.ok(): rclpy.shutdown()

if __name__=='__main__': main()
