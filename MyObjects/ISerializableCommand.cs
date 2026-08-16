namespace MyObjects;

public interface ISerializableCommand : ICommand<Unit>
{
    static abstract ICommand<Unit> Deserialize(string s);
    string Serialize();
}