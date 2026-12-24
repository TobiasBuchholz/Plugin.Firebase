using Plugin.Firebase.Firestore;

namespace Plugin.Firebase.IntegrationTests.Firestore;

public sealed partial class FirestoreFixture
{
    [Fact]
    public async Task gets_document_data_as_typed_nested_dictionaries()
    {
        var sut = CrossFirebaseFirestore.Current;

        var objectMapDocument = GetTestingDocument(sut, "typed-nested-object-map");
        await objectMapDocument.SetDataAsync(new Dictionary<object, object?> {
            {
                "outer",
                new Dictionary<object, object?> {
                    { "name", "nested" },
                    { "count", 3L },
                    { "active", true },
                    { "empty", new Dictionary<object, object?>() },
                    { "inner", new Dictionary<object, object?> { { "value", "deep" } } }
                }
            }
        });
        var objectMaps = (await objectMapDocument.GetDocumentSnapshotAsync<Dictionary<string, Dictionary<string, object?>>>()).Data!;
        var outerObjectMap = objectMaps["outer"];
        Assert.Equal("nested", outerObjectMap["name"]);
        Assert.Equal(3L, Convert.ToInt64(outerObjectMap["count"]));
        Assert.True((bool) outerObjectMap["active"]!);
        Assert.Empty(Assert.IsAssignableFrom<IDictionary<string, object?>>(outerObjectMap["empty"]));
        Assert.Equal(
            "deep",
            Assert.IsAssignableFrom<IDictionary<string, object?>>(outerObjectMap["inner"])["value"]);

        var interfaceMapDocument = GetTestingDocument(sut, "typed-nested-interface-map");
        await interfaceMapDocument.SetDataAsync(new Dictionary<object, object?> {
            {
                "outer",
                new Dictionary<object, object?> {
                    { "label", "interface" },
                    { "nullable", null }
                }
            }
        });
        var interfaceMaps = (await interfaceMapDocument.GetDocumentSnapshotAsync<Dictionary<string, IDictionary<string, object?>>>()).Data!;
        Assert.Equal("interface", interfaceMaps["outer"]["label"]);
        Assert.Null(interfaceMaps["outer"]["nullable"]);

        var longMapDocument = GetTestingDocument(sut, "typed-nested-long-map");
        await longMapDocument.SetDataAsync(new Dictionary<object, object?> {
            {
                "outer",
                new Dictionary<object, object?> {
                    { "one", 1L },
                    { "two", 2 }
                }
            }
        });
        var longMaps = (await longMapDocument.GetDocumentSnapshotAsync<Dictionary<string, Dictionary<string, long>>>()).Data!;
        Assert.Equal(1L, longMaps["outer"]["one"]);
        Assert.Equal(2L, longMaps["outer"]["two"]);
    }

    [Fact]
    public async Task reads_maps_into_struct_model_properties()
    {
        var sut = CrossFirebaseFirestore.Current;
        var document = GetTestingDocument(sut, "typed-nested-struct-models");
        await document.SetDataAsync(new Dictionary<object, object?> {
            { "home", new Dictionary<object, object?> { { NestedAddress.CityField, "Lisbon" } } },
            { "work", new Dictionary<object, object?> { { NestedAddress.CityField, "Porto" } } }
        });

        var data = (await document.GetDocumentSnapshotAsync<StructModelsDocument>()).Data!;

        // a nullable struct property is filled like the struct itself, instead of being left null
        Assert.Equal("Lisbon", data.Home?.City);
        Assert.Equal("Porto", data.Work.City);
    }

    [Fact]
    public async Task reads_a_map_into_a_struct_property_with_firestore_properties()
    {
        var sut = CrossFirebaseFirestore.Current;
        var document = GetTestingDocument(sut, "typed-nested-attributed-struct");
        await document.SetDataAsync(new Dictionary<object, object?> {
            { AttributedStructDocument.CounterField, new Dictionary<object, object?> { { AttributedCounter.CountField, 7L } } }
        });

        var data = (await document.GetDocumentSnapshotAsync<AttributedStructDocument>()).Data!;

        // a struct without IFirestoreObject has always been filled from a map, so the target check lets it through
        Assert.Equal(7L, data.Counter.Count);
    }

    [Fact]
    public async Task reads_a_map_into_a_model_property_that_can_be_enumerated()
    {
        var sut = CrossFirebaseFirestore.Current;
        var document = GetTestingDocument(sut, "typed-nested-enumerable-model");
        await document.SetDataAsync(new Dictionary<object, object?> {
            { "team", new Dictionary<object, object?> { { "name", "blue" } } }
        });

        var data = (await document.GetDocumentSnapshotAsync<EnumerableModelDocument>()).Data!;

        // a model that implements IEnumerable is read from its map, not treated as a collection
        Assert.Equal("blue", data.Team?.Name);
    }
}