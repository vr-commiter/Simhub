using TrueGearSDK;


namespace MyTrueGear
{
    public class TrueGearMod
    {
        private static TrueGearPlayer _player = null;

        public TrueGearMod() 
        {
            _player = new TrueGearPlayer("-10003","Simhub");
            _player.Start();
        }


        public void Play(string Event)
        { 
            _player.SendPlay(Event);
            SimHub.Logging.Current.Info($"PlayEvent :{Event}");
        }

    }
}
