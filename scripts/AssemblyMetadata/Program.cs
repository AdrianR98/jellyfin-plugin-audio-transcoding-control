using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Text.Json;
using var stream = File.OpenRead(args[0]);
using var pe = new PEReader(stream);
var reader = pe.GetMetadataReader();
var assembly = reader.GetAssemblyDefinition();
string? framework = null;
foreach (var handle in assembly.GetCustomAttributes()) {
 var attr = reader.GetCustomAttribute(handle);
 if (attr.Constructor.Kind != HandleKind.MemberReference) continue;
 var member = reader.GetMemberReference((MemberReferenceHandle)attr.Constructor);
 if (member.Parent.Kind != HandleKind.TypeReference) continue;
 var type = reader.GetTypeReference((TypeReferenceHandle)member.Parent);
 if (reader.GetString(type.Namespace) != "System.Runtime.Versioning" || reader.GetString(type.Name) != "TargetFrameworkAttribute") continue;
 var blob = reader.GetBlobReader(attr.Value);
 if (blob.ReadUInt16() != 1) throw new InvalidDataException("Invalid attribute");
 framework = blob.ReadSerializedString();
}
Console.WriteLine(JsonSerializer.Serialize(new {name=reader.GetString(assembly.Name),version=assembly.Version.ToString(),framework}));
