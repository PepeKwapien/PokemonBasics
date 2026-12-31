using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace PokemonBasics.Tests.TestHelpers
{
    // Real answers of PokeAPI from 2026-12-30 (the forms from 2026-12-31), cut down to the fields the tests need: one file per resource, one line per answer.
    // A field that was null or false is left out. The forms are the ones of non-default varieties. Types have only their first pokemon and move, but Shadow has all its moves.
    public static class PokeApiTestData
    {
        public static List<T> Load<T>(string resource)
        {
            string file = Path.Combine(AppContext.BaseDirectory, "TestData", "PokeApi", $"{resource}.json");

            return JsonSerializer.Deserialize<List<T>>(File.ReadAllText(file))!;
        }
    }
}
