namespace MemeCoinExchange.Core.Results;

/// <summary>
/// The messages a submission earned, per field, in the order its rules ran. Each message is either
/// <see cref="AddMalformed">malformed</see> (missing, or not readable as the field's kind of value) or a
/// <see cref="AddBrokenRule">broken rule</see> (read fine, but not allowed). Keys are the request's camelCase JSON
/// field names, so the web app shows each message under its field.
/// </summary>
public sealed class FieldErrors
{
    private readonly Dictionary<string, List<string>> _messages = [];

    public bool IsEmpty => _messages.Count == 0;

    /// <summary>True when any field was missing or unreadable, which makes the whole request a 400.</summary>
    public bool IsMalformed { get; private set; }

    /// <summary>The field was blank, or couldn't be read: not a number, too many decimal places.</summary>
    public void AddMalformed(string field, string message)
    {
        IsMalformed = true;
        Add(field, message);
    }

    /// <summary>The field was read, but its value breaks a rule: out of range, taken, more than the User has.</summary>
    public void AddBrokenRule(string field, string message) => Add(field, message);

    /// <summary>Every field's messages, first broken first. The form shows each field's first message.</summary>
    public IDictionary<string, string[]> ToDictionary() =>
        _messages.ToDictionary(field => field.Key, field => field.Value.ToArray());

    private void Add(string field, string message)
    {
        if (!_messages.TryGetValue(field, out var messages))
        {
            _messages[field] = messages = [];
        }
        messages.Add(message);
    }
}
