using System.Security.Cryptography;

namespace DoAnTotNghiep.Areas.Admin.Services;

public static class TemporaryStudentPassword
{
    private const string Upper = "ABCDEFGHJKLMNPQRSTUVWXYZ";
    private const string Lower = "abcdefghijkmnpqrstuvwxyz";
    private const string Digits = "23456789";
    private const string Symbols = "!@#$%+-_?";
    private const string All = Upper + Lower + Digits + Symbols;

    public static string Generate()
    {
        var characters = new char[16];
        characters[0] = Pick(Upper);
        characters[1] = Pick(Lower);
        characters[2] = Pick(Digits);
        characters[3] = Pick(Symbols);
        for (var i = 4; i < characters.Length; i++) characters[i] = Pick(All);
        for (var i = characters.Length - 1; i > 0; i--)
        {
            var other = RandomNumberGenerator.GetInt32(i + 1);
            (characters[i], characters[other]) = (characters[other], characters[i]);
        }
        return new string(characters);
    }

    private static char Pick(string alphabet) => alphabet[RandomNumberGenerator.GetInt32(alphabet.Length)];
}
