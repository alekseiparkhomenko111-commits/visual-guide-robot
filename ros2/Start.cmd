@echo off
cd /d "%~dp0"
wsl.exe -d Ubuntu-22.04 -- bash -c "source /opt/ros/humble/setup.bash && export ROS_DOMAIN_ID=77 ROS_LOCALHOST_ONLY=1 && python3 run.py"
