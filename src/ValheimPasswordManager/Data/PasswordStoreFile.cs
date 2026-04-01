using System.Collections.Generic;
using System.Runtime.Serialization;

namespace ValheimPasswordManager.Data
{
    [DataContract]
    public sealed class PasswordStoreFile
    {
        [DataMember(Name = "entries")]
        public List<SavedPasswordEntry> entries = new List<SavedPasswordEntry>();
    }
}