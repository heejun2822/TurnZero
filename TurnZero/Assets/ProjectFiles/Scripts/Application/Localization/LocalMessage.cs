namespace TurnZero
{
    public sealed class LocalMessage
    {
        public string Key { get; }
        public object[] Arguments { get; }

        public LocalMessage(string key, params object[] arguments)
        {
            Key = key;
            Arguments = arguments;
        }

        public override string ToString()
        {
            return GameText.Get(Key, Arguments);
        }
    }
}
