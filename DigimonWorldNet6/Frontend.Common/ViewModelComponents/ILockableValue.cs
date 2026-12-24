namespace DigimonWorld.Frontend.Common.ViewModelComponents;

public interface ILockableValue
{
    bool IsLocked { get; set; }

    void PushLockedValueToMemory();
}
