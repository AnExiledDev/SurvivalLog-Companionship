using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using Xunit;

namespace Companionship.Tests;

/// <summary>
/// Her harvest goes to tagged storage by changing the list of items AE_HarvestPlant.DeliverAll hands out. The hook takes
/// that list as the first argument, so the method has to be there once, with the list first.
/// </summary>
[Trait("Category", "GameBuild")]
public class HarvestHookGameBuildTests
{
    [Fact]
    public void The_game_still_hands_out_a_harvest_as_a_list_of_items()
    {
        using var file = File.OpenRead(HotUpdate());
        using var pe = new PEReader(file);
        var reader = pe.GetMetadataReader();

        var deliver = Assert.Single(reader.TypeDefinitions.Select(reader.GetTypeDefinition)
            .Where(type => reader.GetString(type.Name) == "AE_HarvestPlant")
            .SelectMany(type => type.GetMethods()).Select(reader.GetMethodDefinition),
            method => reader.GetString(method.Name) == "DeliverAll");

        Assert.Equal(new[] { "items", "deliver", "currentHour" },
            deliver.GetParameters().Select(reader.GetParameter).Where(p => p.SequenceNumber > 0).OrderBy(p => p.SequenceNumber).Select(p => reader.GetString(p.Name)));

        // Static, 3 parameters, returns nothing, and the first is a class made from two ints: Dictionary<int, int>.
        var signature = reader.GetBlobReader(deliver.Signature);

        Assert.Equal((0, 3, 0x01), (signature.ReadByte(), signature.ReadCompressedInteger(), signature.ReadByte()));
        Assert.Equal((0x15, 0x12), (signature.ReadByte(), signature.ReadByte()));

        var type = signature.ReadTypeHandle();

        Assert.Equal("Dictionary`2", reader.GetString(reader.GetTypeReference((TypeReferenceHandle)type).Name));
        Assert.Equal((2, 0x08, 0x08), (signature.ReadCompressedInteger(), signature.ReadByte(), signature.ReadByte()));
    }

    private static string HotUpdate()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir != null; dir = dir.Parent)
        {
            var file = Path.Combine(dir.FullName, "game-ref", "BepInEx", "interop", "HotUpdate.dll");

            if (File.Exists(file)) return file;
        }

        throw new FileNotFoundException("no game-ref above the tests; run tools/refresh-game-ref.sh");
    }
}
