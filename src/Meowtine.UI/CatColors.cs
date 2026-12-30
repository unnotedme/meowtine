namespace Meowtine.UI;

public record CatColors(
    string Fur, string Line, string Chest, string Iris, string Paw, string Muz,
    string Mark, string Inner, string Nose, string EarL, string EarR, string Tip,
    string Hair, string Tuft, string Toe, string Lid, string Smile, string Gl, string Gr)
{
    public static CatColors For(string breed) => breed switch
    {
        "tuxedo" => Make("#3D3D43", "#0F0F12", "#FFFFFF", "#7BE03A", smile: "#0A0A0C"),
        "tabby" => Make("#C4A384", "#432419", "#FFF0DB", "#FFC21A", mark: "#6E4534"),
        "ragdoll" => Make("#FFF4E6", "#573336", "#FFFFFF", "#3FB4FF",
            ear: "#B08A78", tip: "#B08A78", hair: "#B08A78", lid: "#94705F"),
        "black" => Make("#333338", "#09090B", "#4C4C53", "#FFD91A", paw: "#333338",
            muz: "#5C5C64", lid: "#232327", inner: "#8A6A74", nose: "#A9838E", smile: "#D9D9DE"),
        "calico" => Make("#FFFAF0", "#4B2836", "#FFFFFF", "#22CFA0",
            tip: "#4A4166", hair: "#FF9A3D") with { EarL = "#FF9A3D", EarR = "#4A4166" },
        "siamese" => Make("#FFEBC6", "#452018", "#FFF7E4", "#28A8FF", paw: "#7B5344", muz: "#A67A66",
            ear: "#7B5344", tip: "#7B5344", hair: "#7B5344", smile: "#FFEBC6", inner: "#D99A93"),
        "glitch" => Make("url(#mt-holo)", "#3B2196", "#FFFFFF", "#FF4FC3",
            ear: "#FF8ACB", tip: "#C6F25E", hair: "#6FDCFF"),
        _ => Make("#FFA531", "#7A2A0A", "#FFF1CF", "#4CCB3F", mark: "#E0560F")
            with { Gl = "translate(4 5)", Gr = "translate(3 -7)" },
    };

    // Four colours are required. The rest fall back to a sensible one.
    private static CatColors Make(string fur, string line, string chest, string iris,
        string? paw = null, string? muz = null, string? mark = null, string? inner = null,
        string? nose = null, string? ear = null, string? tip = null, string? hair = null,
        string? lid = null, string? smile = null) =>
        new(fur, line, chest, iris, paw ?? chest, muz ?? chest, mark ?? "#000000",
            inner ?? "#FF9DBF", nose ?? "#FF5C8F", ear ?? fur, ear ?? fur, tip ?? chest,
            hair ?? fur, chest, line, lid ?? fur, smile ?? line, "", "");
}
