using SpacetimeDB;

public static partial class Module
{
    [Table(Name = "user", Public = true)]
    public partial class User
    {
        [PrimaryKey]
        public Identity UserIdentity;
        public string? Name;
        public bool Online;
    }
    
    [Table (Name = "message", Public = true)]
    public partial class Message
    {
        public Identity Sender;
        public Timestamp Sent;
        public string Text = "";
    }

    [Reducer]
    public static void SetName(ReducerContext ctx, string name)
    {
        // Ensure that the provided name is valid (i.e. not null or empty)
        name = ValidateName(name);
        // A row of the table User if ctx.Sender Identity exists in table user; else null
        var userIdentityIfInDb = ctx.Db.user.UserIdentity.Find(ctx.Sender);
        // If Identity attached to ctx is not a valid User in the User table, then do nothing
        if (userIdentityIfInDb == null) return;
        // Access the Name attribute from the returned tuple
        userIdentityIfInDb.Name = name;
        // Update the UserIdentity field of the tuple identified by userIdentityIfInDb
        ctx.Db.user.UserIdentity.Update(userIdentityIfInDb);
    }

    private static string ValidateName(string name)
    {
        return string.IsNullOrEmpty(name) ? throw new Exception("Names must not be empty") : name;
    }

    [Reducer]
    public static void SendMessage(ReducerContext ctx, string text)
    {
        text = ValidateMessage(text);
        Log.Info(text);
        ctx.Db.message.Insert(
            new Message
            {
                Sender = ctx.Sender,
                Text = text,
                Sent = ctx.Timestamp,
            }
        );
    }
    
    /// Takes a message's text and checks if it's acceptable to send.
    private static string ValidateMessage(string text)
    {
        return string.IsNullOrEmpty(text) ? throw new ArgumentException("Messages must not be empty") : text;
    }

    [Reducer(ReducerKind.ClientConnected)]
    public static void ClientConnected(ReducerContext ctx)
    {
        Log.Info($"Connect {ctx.Sender}");

        if (ctx.Db.user.UserIdentity.Find(ctx.Sender) is { } user)
        {
            user.Online = true;
            ctx.Db.user.UserIdentity.Update(user);
        }
        else
        {
            ctx.Db.user.Insert(
                new User
                {
                    Name = null,
                    UserIdentity = ctx.Sender,
                    Online = true,
                }
            );
        }
    }
    
    [Reducer(ReducerKind.ClientDisconnected)]
    public static void ClientDisconnected(ReducerContext ctx)
    {
        if (ctx.Db.user.UserIdentity.Find(ctx.Sender) is { } user)
        {
            // This user should exist, so set `Online: false`.
            user.Online = false;
            ctx.Db.user.UserIdentity.Update(user);
        }
        else
        {
            // User does not exist, log warning
            Log.Warn("Warning: No user found for disconnected client.");
        }
    }
}














