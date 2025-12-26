using GameReaderCommon;
using MyTrueGear;
using SimHub.Plugins;
using System;
using System.Collections.Generic;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Threading;
using System.Windows.Media;

namespace User.PluginSdkDemo
{
    [PluginDescription("TrueGear plugin for Simhub")]
    [PluginAuthor("HuangLY")]
    [PluginName("Simhub_TrueGear")]
    public class DataPluginDemo : IPlugin, IDataPlugin
    {
        public DataPluginDemoSettings Settings;

        public PluginManager PluginManager { get; set; }

        double lastTime = 0;
        bool isInit = true;
        int isEngineStart = 0;
        Thread runSendTrueGearEventThread;
        TrueGearMod _TrueGear;

        public void DataUpdate(PluginManager pluginManager, ref GameData data)
        {
            
            if (data == null)
            {
                return;
            }
            // Define the value of our property (declared in init)
            if (data.GameRunning && !data.GamePaused)
            {
                string formattedTime = $"{data.FrameTime.Hour:D2}{data.FrameTime.Minute:D2}{data.FrameTime.Second:D2}{data.FrameTime.Millisecond:D3}";
                double time = double.Parse(formattedTime);
                if (isInit)
                {
                    isInit = false;
                    lastTime = time;
                    return;
                }
                double timeDiffSeconds = (time - lastTime) / 1000;
                double speedDiffMs = data.NewData.SpeedKmh - data.OldData.SpeedKmh;
                double acceleration = speedDiffMs / timeDiffSeconds;

                SimHub.Logging.Current.Info("---------------------------------------------------");
                if (isEngineStart != data.NewData.EngineStarted)
                {
                    isEngineStart = data.NewData.EngineStarted;
                    if (data.NewData.EngineStarted == 1)
                    {
                        //SimHub.Logging.Current.Info("StartEngine");
                        AddTrueGearEvent("StartEngine");
                    }
                    else
                    {
                        //SimHub.Logging.Current.Info("EndEngine");
                        AddTrueGearEvent("EndEngine");
                    }
                }
                if (acceleration < -200)
                {
                    SimHub.Logging.Current.Info("VehicleCollision");
                    SimHub.Logging.Current.Info(acceleration);
                    AddTrueGearEvent("VehicleCollision");
                }
                if (data.NewData.Brake > 0 && acceleration < 0 && data.NewData.EngineStarted == 1)
                {
                    //SimHub.Logging.Current.Info("Brake");
                    AddTrueGearEvent("Brake");
                }
                double frontWheelRPSDiff = Math.Abs(data.NewData.FeedbackData.FrontLeftWheelRPS - data.NewData.FeedbackData.FrontRightWheelRPS);
                if (frontWheelRPSDiff > 0.1 && data.NewData.SpeedKmh > 3)
                {
                    if (data.NewData.FeedbackData.FrontLeftWheelRPS < data.NewData.FeedbackData.FrontRightWheelRPS)
                    {
                        int power = Math.Abs((int)(frontWheelRPSDiff / 0.5));
                        if (power > 5) power = 5;
                        //SimHub.Logging.Current.Info("TurnLeft");
                        //SimHub.Logging.Current.Info(frontWheelRPSDiff);
                        AddTrueGearEvent("TurnLeft" + power);
                    }
                    else if (data.NewData.FeedbackData.FrontLeftWheelRPS > data.NewData.FeedbackData.FrontRightWheelRPS)
                    {
                        int power = Math.Abs((int)(frontWheelRPSDiff / 0.5));
                        if (power > 5) power = 5;
                        //SimHub.Logging.Current.Info("TurnRight");
                        //SimHub.Logging.Current.Info(frontWheelRPSDiff);
                        AddTrueGearEvent("TurnRight" + power);
                    }
                }
                if (Math.Abs(data.NewData.FeedbackData.LocalVelocity.Lateral) > 5 )
                {
                    if (data.NewData.FeedbackData.LocalVelocity.Lateral < 0)
                    {
                        AddTrueGearEvent("LeftSlip");
                    }
                    else
                    {
                        AddTrueGearEvent("RightSlip");
                    }
                }
                else if (Math.Abs(data.NewData.FeedbackData.LocalVelocity.Lateral) > 0.5)
                {
                    if (data.NewData.FeedbackData.LocalVelocity.Lateral < 0)
                    {
                        AddTrueGearEvent("TurnLeft0");
                    }
                    else
                    {
                        AddTrueGearEvent("TurnRight0");
                    }
                }
                if (data.NewData.Rpms > 0 && acceleration != 0 && data.NewData.Throttle > 0)
                {
                    if (acceleration == 0) return;
                    int power = Math.Abs((int)(data.NewData.Rpms / 1500));
                    if (power > 7) power = 7;
                    //SimHub.Logging.Current.Info("Rpms");
                    //SimHub.Logging.Current.Info(data.NewData.Rpms);
                    AddTrueGearEvent("Rpms" + power);
                }

                if ((data.NewData.FeedbackData.WheelsOnKerbs[0] || data.NewData.FeedbackData.WheelInGrassOrGravel[0]) && data.NewData.SpeedKmh > 15)
                {
                    //SimHub.Logging.Current.Info("FrontLeftWheelFeedback");
                    AddTrueGearEvent("FrontLeftWheelFeedback");
                }
                if ((data.NewData.FeedbackData.WheelsOnKerbs[1] || data.NewData.FeedbackData.WheelInGrassOrGravel[1]) && data.NewData.SpeedKmh > 15)
                {
                    //SimHub.Logging.Current.Info("FrontRightWheelFeedback");
                    AddTrueGearEvent("FrontRightWheelFeedback");
                }
                if ((data.NewData.FeedbackData.WheelsOnKerbs[2] || data.NewData.FeedbackData.WheelInGrassOrGravel[2]) && data.NewData.SpeedKmh > 15)
                {
                    //SimHub.Logging.Current.Info("RearLeftWheelFeedback");
                    AddTrueGearEvent("RearLeftWheelFeedback");
                }
                if ((data.NewData.FeedbackData.WheelsOnKerbs[3] || data.NewData.FeedbackData.WheelInGrassOrGravel[3]) && data.NewData.SpeedKmh > 15)
                {
                    //SimHub.Logging.Current.Info("RearRightWheelFeedback");
                    AddTrueGearEvent("RearRightWheelFeedback");
                }
                if (data.OldData.Gear != data.NewData.Gear)
                {
                    int oldGear = 0;
                    int newGear = 0;
                    if (data.OldData.Gear == "R")
                    {
                        oldGear = -1;
                    }
                    else if (data.OldData.Gear == "N")
                    {
                        oldGear = 0;
                    }
                    else 
                    {
                        oldGear = int.Parse(data.OldData.Gear);
                    }

                    if (data.NewData.Gear == "R")
                    {
                        newGear = -1;
                    }
                    else if (data.NewData.Gear == "N")
                    {
                        newGear = 0;
                    }
                    else
                    {
                        newGear = int.Parse(data.NewData.Gear);
                    }
                    if (newGear > oldGear)
                    {
                        AddTrueGearEvent("GearShiftUP");
                    }
                    else
                    {
                        AddTrueGearEvent("GearShiftDown");
                    }
                }

                //SimHub.Logging.Current.Info("---------------------------------------------------");
                //SimHub.Logging.Current.Info($"EngineStarted :{data.NewData.EngineStarted}");
                //SimHub.Logging.Current.Info($"Time : {time}");
                //SimHub.Logging.Current.Info($"lastTime : {lastTime}");
                //SimHub.Logging.Current.Info($"Acceleration :{acceleration}");
                //SimHub.Logging.Current.Info($"OldSpeedKmh :{data.OldData.SpeedKmh}");
                //SimHub.Logging.Current.Info($"NewSpeedKmh :{data.NewData.SpeedKmh}");
                //SimHub.Logging.Current.Info($"Rpms :{data.NewData.Rpms}");
                //SimHub.Logging.Current.Info($"Lateral :{data.NewData.FeedbackData.LocalVelocity.Lateral}");
                //SimHub.Logging.Current.Info($"FrontLeftWheelRPS :{data.NewData.FeedbackData.FrontLeftWheelRPS}");
                //SimHub.Logging.Current.Info($"FrontRightWheelRPS :{data.NewData.FeedbackData.FrontRightWheelRPS}");
                //SimHub.Logging.Current.Info($"RearLeftWheelRPS :{data.NewData.FeedbackData.RearLeftWheelRPS}");
                //SimHub.Logging.Current.Info($"RearRightWheelRPS :{data.NewData.FeedbackData.RearRightWheelRPS}");
                //SimHub.Logging.Current.Info($"FrontLeftWheelSlip :{data.NewData.FeedbackData.FrontLeftWheelSlip}"); 
                //SimHub.Logging.Current.Info($"FrontRightWheelSlip :{data.NewData.FeedbackData.FrontRightWheelSlip}");
                //SimHub.Logging.Current.Info($"RearLeftWheelSlip :{data.NewData.FeedbackData.RearLeftWheelSlip}");
                //SimHub.Logging.Current.Info($"RearRightWheelSlip :{data.NewData.FeedbackData.RearRightWheelSlip}");
                //SimHub.Logging.Current.Info($"Brake :{data.NewData.Brake}");
                //SimHub.Logging.Current.Info($"Gear :{data.NewData.Gear}");
                //SimHub.Logging.Current.Info($"Throttle :{data.NewData.Throttle}");
                //SimHub.Logging.Current.Info($"WheelsOnKerbs0 :{data.NewData.FeedbackData.WheelsOnKerbs[0]}");
                //SimHub.Logging.Current.Info($"WheelsOnKerbs1 :{data.NewData.FeedbackData.WheelsOnKerbs[1]}");
                //SimHub.Logging.Current.Info($"WheelsOnKerbs2 :{data.NewData.FeedbackData.WheelsOnKerbs[2]}");
                //SimHub.Logging.Current.Info($"WheelsOnKerbs3 :{data.NewData.FeedbackData.WheelsOnKerbs[3]}");
                //SimHub.Logging.Current.Info($"WheelInGrassOrGravel0 :{data.NewData.FeedbackData.WheelInGrassOrGravel[0]}");
                //SimHub.Logging.Current.Info($"WheelInGrassOrGravel1 :{data.NewData.FeedbackData.WheelInGrassOrGravel[1]}");
                //SimHub.Logging.Current.Info($"WheelInGrassOrGravel2 :{data.NewData.FeedbackData.WheelInGrassOrGravel[2]}");
                //SimHub.Logging.Current.Info($"WheelInGrassOrGravel3 :{data.NewData.FeedbackData.WheelInGrassOrGravel[3]}");
                lastTime = time;
            }
            else
            {
                isInit = true;
            }
        }

        List<string> eventList = new List<string>();
        private readonly object _eventListLock = new object();

        private void AddTrueGearEvent(string gameEvent)
        {
            lock (_eventListLock)
            {
                // 修复语法错误：使用gameEvent而非未定义的e
                if (eventList.Contains(gameEvent))
                    return;
                eventList.Add(gameEvent);
            }
            //if (eventList.Contains(gameEvent)) return;
            //eventList.Add(gameEvent);
        }

        private void SendTrueGearEvent()
        {
            while (true)
            {
                List<string> tmpEventList = null;

                lock (_eventListLock)
                {
                    if (eventList.Count > 0)
                    {
                        tmpEventList = eventList.ToList();
                        eventList.Clear();
                    }
                }

                if (tmpEventList != null && tmpEventList.Count > 0)
                {
                    SimHub.Logging.Current.Info("---------------------------------------------------");
                    foreach (string e in tmpEventList)
                    {
                        SimHub.Logging.Current.Info(e);
                        _TrueGear.Play(e);
                    }
                }

                Thread.Sleep(100);


                //if (eventList.Count > 0)
                //{

                //    SimHub.Logging.Current.Info("---------------------------------------------------");
                //    foreach (string e in tmpEventList)
                //    {
                //        SimHub.Logging.Current.Info(e);
                //        _TrueGear.Play(e);
                //    }
                //    eventList.Clear();
                //}    
                //Thread.Sleep(100);
            }
        }
        public void End(PluginManager pluginManager)
        {
            if(runSendTrueGearEventThread != null) runSendTrueGearEventThread.Abort();
            this.SaveCommonSettings("GeneralSettings", Settings);
        }

        public void Init(PluginManager pluginManager)
        {
            SimHub.Logging.Current.Info("Starting plugin");
            if (_TrueGear == null) _TrueGear = new TrueGearMod();
            if (runSendTrueGearEventThread == null) runSendTrueGearEventThread = new Thread(SendTrueGearEvent);
            runSendTrueGearEventThread.Start();
        }
    }
}