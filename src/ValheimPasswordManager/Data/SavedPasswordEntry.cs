using System.Runtime.Serialization;

namespace ValheimPasswordManager.Data
{
    [DataContract]
    public sealed class SavedPasswordEntry
    {
        [DataMember(Name = "password")]
        public string password = string.Empty;

        [DataMember(Name = "createdAtUtc")]
        public string createdAtUtc = string.Empty;

        [DataMember(Name = "lastUsedUtc")]
        public string lastUsedUtc = string.Empty;
    }
}