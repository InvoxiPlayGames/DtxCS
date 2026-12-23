using System;
using System.Collections.Generic;

namespace DtxCS.DataTypes
{
  /// <summary>
  /// The most basic element of dta.
  /// </summary>
  public class DataAtom : DataNode
  {
    DataType type;
    string sData;
    int iData;
    float fData;

    /// <summary>
    /// The type of this Atom.
    /// </summary>
    public override DataType Type => type;

    public override DataNode Evaluate() => this;

    /// <summary>
    /// The value of this Atom.
    /// </summary>
    public int Int
    {
      get
      {
        if (type == DataType.INT)
          return iData;
        else throw new Exception("Data is not int");
      }
    }

    /// <summary>
    /// The value of this Atom.
    /// </summary>
    public float Float
    {
      get
      {
        if (type == DataType.FLOAT)
          return fData;
        else throw new Exception("Data is not float");
      }
    }

    /// <summary>
    /// The value of this Atom.
    /// </summary>
    public string String
    {
      get
      {
        if (type == DataType.STRING)
          return sData;
        else throw new Exception("Data is not string");
      }
    }

    /// <summary>
    /// Construct an Atom whose value is a string or symbol.
    /// </summary>
    /// <param name="data">The value assigned to this atom.</param>
    public DataAtom(string data)
    {
      type = DataType.STRING;
      // Store the string as-is. Escape sequences (\q, \n, \t) are only meaningful in DTA
      // text and are handled by the text parser/writer, not here, so a string read from a
      // DTB is never altered.
      sData = data;
    }

    /// <summary>
    /// Escapes a string for DTA text the way the game's lexer expects:
    /// " becomes \q, newline becomes \n, tab becomes \t. The game has no escape for a
    /// backslash, so a literal \q, \n or \t inside a string cannot be represented.
    /// </summary>
    public static string EscapeString(string s)
    {
      for (int i = 0; i + 1 < s.Length; i++)
      {
        if (s[i] == '\\' && (s[i + 1] == 'q' || s[i + 1] == 'n' || s[i + 1] == 't'))
          throw new Exception($"String contains a literal \\{s[i + 1]}, which DTA text cannot represent: {s}");
      }
      return s.Replace("\"", "\\q").Replace("\n", "\\n").Replace("\t", "\\t");
    }

    /// <summary>
    /// Reverses <see cref="EscapeString"/> exactly like the game does: a backslash followed by
    /// q, n or t is replaced; any other backslash is kept as-is.
    /// </summary>
    public static string UnescapeString(string s)
    {
      if (s.IndexOf('\\') < 0) return s;
      var sb = new System.Text.StringBuilder(s.Length);
      for (int i = 0; i < s.Length; i++)
      {
        if (s[i] == '\\' && i + 1 < s.Length)
        {
          char n = s[i + 1];
          if (n == 'q') { sb.Append('"'); i++; continue; }
          if (n == 'n') { sb.Append('\n'); i++; continue; }
          if (n == 't') { sb.Append('\t'); i++; continue; }
        }
        sb.Append(s[i]);
      }
      return sb.ToString();
    }

    static bool SameFloat(float a, float b) => BitConverter.ToInt32(BitConverter.GetBytes(a), 0) == BitConverter.ToInt32(BitConverter.GetBytes(b), 0);

    /// <summary>
    /// Parses a DTA float token the way the game does (atof, then narrowed to float).
    /// Accepts forms like "1.", ".5", "-.5" and even "." (= 0).
    /// </summary>
    public static float ParseFloat(string s)
    {
      int expAt = s.IndexOfAny(new[] { 'e', 'E' });
      string mant = expAt < 0 ? s : s.Substring(0, expAt);
      bool hasDigit = false;
      foreach (char c in mant) if (c >= '0' && c <= '9') { hasDigit = true; break; }
      if (!hasDigit) return mant.StartsWith("-") ? -0.0f : 0.0f;
      return (float)double.Parse(s, System.Globalization.NumberStyles.Float, System.Globalization.NumberFormatInfo.InvariantInfo);
    }

    /// <summary>
    /// Formats a float as the shortest decimal text that reads back to exactly the same value,
    /// always with a decimal point and never in exponent form (so the game lexes it as a float).
    /// </summary>
    public static string FormatFloat(float f)
    {
      if (float.IsNaN(f) || float.IsInfinity(f))
        throw new Exception("NaN/Infinity cannot be written to DTA text.");
      string s = null;
      for (int p = 1; p <= 9; p++)
      {
        s = f.ToString("G" + p, System.Globalization.NumberFormatInfo.InvariantInfo);
        if (SameFloat(ParseFloat(s), f)) break;
      }
      bool neg = s.StartsWith("-");
      if (neg) s = s.Substring(1);
      int e = s.IndexOfAny(new[] { 'e', 'E' });
      if (e >= 0)
      {
        // expand d.dddE+xx into plain positional notation
        int exp = int.Parse(s.Substring(e + 1), System.Globalization.NumberFormatInfo.InvariantInfo);
        string mant = s.Substring(0, e);
        int point = mant.IndexOf('.');
        string digits = point < 0 ? mant : mant.Remove(point, 1);
        int intLen = (point < 0 ? mant.Length : point) + exp;
        if (intLen <= 0) s = "0." + new string('0', -intLen) + digits;
        else if (intLen >= digits.Length) s = digits + new string('0', intLen - digits.Length);
        else s = digits.Substring(0, intLen) + "." + digits.Substring(intLen);
      }
      if (s.IndexOf('.') < 0) s += ".0";
      if (s.StartsWith(".")) s = "0" + s;
      if (neg || (f == 0 && SameFloat(f, -0.0f))) s = "-" + s;
      if (!SameFloat(ParseFloat(s), f))
        throw new Exception($"Float {f:R} does not round-trip through \"{s}\".");
      return s;
    }

    /// <summary>
    /// Construct an Atom whose value is an integer.
    /// </summary>
    /// <param name="data"></param>
    public DataAtom(int data)
    {
      type = DataType.INT;
      iData = data;
    }

    /// <summary>
    /// Construct an Atom whose value is a floating-point value.
    /// </summary>
    /// <param name="data"></param>
    public DataAtom(float data)
    {
      type = DataType.FLOAT;
      fData = data;
    }

    /// <summary>
    /// The string representation of this Atom.
    /// </summary>
    public override string Name => ToString(true);

    private string ToString(bool name)
    {
      string ret = "";
      switch (type)
      {
        case DataType.STRING:
          ret += name ? sData : "\"" + EscapeString(sData) + "\"";
          break;
        case DataType.INT:
          ret += iData.ToString(System.Globalization.NumberFormatInfo.InvariantInfo);
          break;
        case DataType.FLOAT:
          // Shortest text that reads back as the identical float (the old "0.0#" format
          // rounded to two decimals, e.g. 0.016 -> 0.02, 0.0001 -> 0.0).
          ret += FormatFloat(fData);
          break;
      }
      return ret;
    }

    /// <summary>
    /// Returns the string representation of this Atom.
    /// </summary>
    /// <returns></returns>
    public override string ToString() => ToString(false);
  }

  public class DataVariable : DataNode
  {
    static Dictionary<string, DataVariable> vars = new Dictionary<string, DataVariable>();

    public override string Name { get; }
    public override string ToString() => Name;
    
    public override DataType Type => DataType.VARIABLE;

    public DataNode Value { get; set; }

    public override DataNode Evaluate() => Value;

    public static DataVariable Var(string name)
    {
      DataVariable ret;
      if (!vars.TryGetValue(name, out ret))
        vars.Add(name, ret = new DataVariable(name, new DataAtom(0)));
      return ret;
    }

    /// <summary>
    /// Makes a data variable. Scoping not implemented because we're not an interpreter.
    /// Don't give this the $.
    /// </summary>
    /// <param name="name"></param>
    private DataVariable(string name, DataNode value)
    {
      Name = "$" + name;
      Value = value;
    }
  }

  public class DataSymbol : DataNode
  {
    static Dictionary<string, DataSymbol> symbols = new Dictionary<string, DataSymbol>();

    public static DataSymbol Symbol(string value)
    {
      DataSymbol ret;
      if (!symbols.TryGetValue(value, out ret))
        symbols.Add(value, ret = new DataSymbol(value));
      return ret;
    }

    public override string Name => value;
    public override DataNode Evaluate() => this;

    public override DataType Type => DataType.SYMBOL;

    private string value;
    private bool quote;

    private DataSymbol(string value)
    {
      this.value = value;
      quote = NeedsQuotes(value);
    }

    /// <summary>
    /// True if the symbol would not read back as this same symbol when written unquoted.
    /// Matches the game's lexer: whitespace and brackets end a symbol; a leading # $ ; " '
    /// or // /* starts something else; and text that looks like a number or the
    /// kDataInvalid keyword is read as that instead (e.g. '2550', '', '1.5').
    /// </summary>
    public static bool NeedsQuotes(string s)
    {
      if (s.Length == 0) return true;
      foreach (var c in s)
      {
        if (c == ' ' || c == '\r' || c == '\n' || c == '\t'
          || c == '(' || c == ')' || c == '{' || c == '}'
          || c == '[' || c == ']')
          return true;
      }
      char c0 = s[0];
      if (c0 == '#' || c0 == '$' || c0 == ';' || c0 == '"' || c0 == '\'') return true;
      if (s.StartsWith("//") || s.StartsWith("/*")) return true;
      if (s == DataInvalid.Keyword) return true;
      return DTX.LooksLikeNumber(s);
    }

    public override string ToString()
    {
      if (!quote) return Name;
      if (Name.IndexOf('\'') >= 0)
        throw new Exception($"Symbol cannot be written to DTA text: {Name}");
      return $"'{Name}'";
    }
  }

  /// <summary>
  /// The "invalid / no value" node (DTB type 6). Written in DTA text as kDataInvalid.
  /// Scripts use it as an empty slot, e.g. {if_else cond kDataInvalid {...}}, so it must be
  /// kept: dropping it shifts the following arguments.
  /// </summary>
  public class DataInvalid : DataNode
  {
    public const string Keyword = "kDataInvalid";
    public override string Name => Keyword;
    public override DataType Type => DataType.EMPTY;
    public override DataNode Evaluate() => this;
    public override string ToString() => Keyword;
  }
}
