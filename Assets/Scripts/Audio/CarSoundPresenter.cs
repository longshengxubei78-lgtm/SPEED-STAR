using System;
using XqLua;
using XqLua.Extension;

public class CarSoundPresenter 
{
    private SoundBank _bank;
    public CarSoundPresenter(SoundBank soundBank)
    {
        _bank = soundBank;
    }

    public void OnDriftChanged(CarState oldCarState, CarState newCarState)
    {
        if(newCarState == CarState.Drift)
        {
            PlaySound("Drift");
        }
        else if (oldCarState == CarState.Drift)
        {
            StopSound("Drift");
        }
    }

    public void PlaySound(string soundName)
    {
        _bank.Play(soundName);
    }
    public void StopSound(string soundName)
    {
        _bank.Stop(soundName);
    }
}