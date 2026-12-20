using MapAssist;

var checks = 0;
void Check(bool condition, string message)
{
    checks++;
    if (!condition) throw new Exception(message);
}

using var input = File.OpenRead(Path.Combine(AppContext.BaseDirectory, "markers.json"));
var catalog = MarkerCatalog.Load(input);
var spiritClue = catalog.Markers.Single(m => m.ItemId == "Clue_Ferryman_MissingCoins");
Check(spiritClue.Category == MarkerKind.Clue && spiritClue.Source == "game" && spiritClue.Verified,
    "The Hospital spirit must be a verified Clue marker at its interaction point.");
Check(Math.Abs(spiritClue.X - -15.11f) < 0.01f && Math.Abs(spiritClue.Y - 35f) < 0.01f,
    "Stolen Oboles must be at the spirit trigger, not the room centre.");
Check(spiritClue.Id.EndsWith(":clue:Clue_Ferryman_MissingCoins:36:19.5") && spiritClue.State == "item",
    "Moving the spirit clue must preserve marker identity and inventory completion tracking.");
Check(catalog.Markers.Where(m => m.Category == MarkerKind.Clue).All(m => m.Source == "game"),
    "Clues must use native interaction positions rather than room-centre placeholders.");
Check(catalog.Markers.Count(m => m.ItemId == "Clue_Brauner_NotreDamePainting") == 2,
    "Both interactions for the Notre-Dame painting clue must remain available.");
const string wallPrefab = "5ca47261-a8c9-4b7a-a5f2-52c00ff595c0";
const string statuePrefab = "bcc12ecd-555d-461f-a01f-d141c80e4761";
var walls = catalog.Markers.Where(m => m.Category == MarkerKind.Wall && m.Source == "game").ToArray();
Check(walls.Length == 100, "Expected 42 destructible walls and 58 door barricades.");
Check(walls.Count(m => m.Id.Contains(wallPrefab)) == 42, "Existing wall marker identities changed.");
Check(walls.Count(m => m.Name == "Break from the west") == 34 && walls.Count(m => m.Name == "Break from the east") == 24,
    "Both directions of door barricades must have their own markers.");
Check(walls.Select(m => m.SaveId).Distinct().Count() == walls.Length, "Walls must use individual context IDs.");
foreach (var wall in walls)
{
    Check(wall.SaveId.Length > 0 && wall.SaveId != wallPrefab && wall.State == "activated", "Wall completion ID is missing or shared.");
    Check(wall.Id.Contains(wallPrefab) || wall.Id.Contains(wall.SaveId), "Unexpected wall marker identity.");
    Check(MarkerRules.CollectionSaveId(wall, wallPrefab) == wall.SaveId, "An old shared alias overrode a wall context ID.");
}
var statues = catalog.Markers.Where(m => m.Category == MarkerKind.Experience).ToArray();
Check(statues.Length == 147 && statues.Select(m => m.SaveId).Distinct().Count() == 147,
    "Each experience stone needs its own save ID.");
foreach (var statue in statues)
    Check(MarkerRules.CollectionSaveId(statue, statuePrefab) == statue.SaveId && statue.SaveId != statuePrefab,
        "The experience statue fix regressed.");

// A pre-existing save with only one broken wall must hide only that wall,
// even if observation files still contain the old shared prefab alias.
var first = walls.Single(m => m.SaveId == "34da7d6c-db1f-4bba-8588-fe1246762e75");
var second = walls.Single(m => m.SaveId == "563c82cc-d453-4c66-b0b1-60e5bb41e2df");
var savedStates = new Dictionary<string, string>
{
    [first.SaveId] = "{\"activated\":true}",
    [wallPrefab] = "{\"activated\":true}"
};
CollectionState Saved(PickupMarker marker) => MarkerRules.ReadCollectionState(
    savedStates.GetValueOrDefault(MarkerRules.CollectionSaveId(marker, wallPrefab)));
Check(Saved(first) == CollectionState.Collected, "A previously broken wall must be recognised before revisiting.");
Check(Saved(second) == CollectionState.Uncollected, "Breaking one wall must not hide another.");
Check(!MarkerRules.ShouldShow(true, true, Saved(first), true, true), "Hide found must hide the broken wall.");
Check(MarkerRules.ShouldShow(true, true, Saved(second), true, true), "Hide found must retain the intact wall.");
Check(MarkerRules.CollectionSaveId(first, "runtime-context") == "runtime-context", "Valid runtime aliases must still work.");
Check(MarkerRules.CollectionSaveId(first, null) == first.SaveId, "A missing alias must use the catalog context ID.");

var unsupported = catalog.Markers.First(m => m.State == "unknown");
var lore = catalog.Markers.First(m => m.State == "observed");
Check(MarkerLabels.Completion(unsupported, CollectionState.Unknown) == "Completion not tracked", "Unsupported tracking needs an explicit label.");
Check(MarkerLabels.Completion(lore, CollectionState.Unknown) == "Read to mark as found", "Lore needs a read-history label.");
Check(MarkerLabels.Completion(first, CollectionState.Unknown) == "Completion unknown", "Unreadable supported state must stay distinct.");
Check(MarkerLabels.Completion(lore, CollectionState.Collected) == "Collected / found", "Observed lore must show as found.");
foreach (var json in new[] { "{}", "corrupt", "{\"activated\":null}", "{\"activated\":\"true\"}" })
{
    var state = MarkerRules.ReadCollectionState(json);
    Check(state == CollectionState.Unknown && MarkerRules.ShouldShow(true, true, state, true, true),
        "Missing or invalid completion evidence must keep markers visible.");
}
Check(MarkerRules.ReadCollectionState("{\"isComplete\":true}", "isComplete") == CollectionState.Collected,
    "Encounter completion must still use its own flag.");
var cemetery = catalog.Markers.Where(m => m.World == "World_Biome_02_InnocentsCemetery").ToArray();
Check(cemetery.Count(m => m.Category == MarkerKind.Wall) == 7 &&
    cemetery.Where(m => m.Category == MarkerKind.Wall).All(m => m.State == "activated"),
    "All seven cemetery walls should be tracked without duplicate guide pins.");
Check(cemetery.Any(m => m.Category == MarkerKind.Wall && m.SaveId == "70b52f96-2b15-4aed-86c8-7ecfcb2900e1"),
    "Read the barricade's context ID, not its parent door.");
Check(cemetery.Count(m => m.State == "encounter") == 8 &&
    !cemetery.Any(m => m.Id is "reference:195662" or "reference:197160"),
    "Guide pins inside neighbouring combat arenas must not remain after the encounter is complete.");
Check(cemetery.Any(m => m.Name == "Platforming Challenge" && m.State == "unknown"),
    "Keep platforming challenges without a completion flag visible.");
foreach (var key in new[] { "activated", "isComplete" })
{
    var done = "{\"" + key + "\":true}";
    var pending = "{\"" + key + "\":false}";
    foreach (var stale in new[] { null, pending, "{}", "invalid" })
    {
        Check(MarkerRules.PermanentState(stale, done, key) == CollectionState.Collected, "Saved completion was lost.");
        Check(MarkerRules.PermanentState(done, stale, key) == CollectionState.Collected, "Runtime completion was lost.");
    }
    Check(MarkerRules.PermanentState(pending, pending, key) == CollectionState.Uncollected, "Incomplete marker was hidden.");
    Check(MarkerRules.PermanentState(null, "{}", key) == CollectionState.Unknown, "Unsupported state should remain unknown.");
}
var talos = catalog.Markers.Where(m => m.Id is "reference:195759" or "reference:197009").OrderBy(m => m.Y).ToArray();
Check(talos.Length == 2 && talos[0].Id == "reference:195759" && talos[1].Id == "reference:197009", "Both floors need their own fight.");
var fights = new Dictionary<string,string> {
    ["c9154ee7-94f1-43ff-b47b-26458ac3c651"] = "{\"state\":2}",
    ["81718905-ff3e-402c-89e6-24e12d5a420f"] = "{\"state\":1}"
};
Check(MarkerRules.PermanentState(null, fights[talos[0].SaveId], "state") == CollectionState.Collected, "Lower fight cleared.");
Check(MarkerRules.PermanentState(null, fights[talos[1].SaveId], "state") == CollectionState.Uncollected, "Upper fight still active.");
Check(MarkerRules.ReadCollectionState("{\"state\":3}", "state") == CollectionState.Unknown, "Unexpected stage must stay visible.");
var upper = catalog.Markers.Single(m => m.Id == "reference:195318");
Check(upper.State == "scripted" && upper.FinalStep == 1 && upper.SaveId == "c9ef1f4d-0821-4a47-b08a-710a322c3767", "Upper Clock Tower fight ID.");
Check(MarkerRules.PermanentState(null, "{\"state\":1}", "state", 1) == CollectionState.Collected, "Upper room ends at one.");
Check(MarkerRules.PermanentState("{\"state\":0}", null, "state", 1) == CollectionState.Uncollected, "Upper room incomplete.");
Check(MarkerRules.PermanentState(null, "{\"state\":2}", "state", 1) == CollectionState.Unknown, "Unexpected upper room step.");
var scripted = catalog.Markers.Where(m => m.State == "scripted").ToArray();
Check(scripted.Length == 12 && scripted.Select(m => m.SaveId).Distinct().Count() == 12, "Each fight needs a distinct controller.");
foreach (var fight in scripted)
{
    string Step(int n) => "{\"state\":" + n + "}";
    Check(MarkerRules.PermanentState(null, Step(fight.FinalStep), "state", fight.FinalStep) == CollectionState.Collected, fight.Id);
    Check(MarkerRules.PermanentState(null, Step(fight.FinalStep - 1), "state", fight.FinalStep) == CollectionState.Uncollected, fight.Id);
}
Console.WriteLine($"Passed {checks} checks; {walls.Length} native walls use individual save IDs.");
