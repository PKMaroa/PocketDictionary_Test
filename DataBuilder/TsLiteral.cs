using System.Text;

namespace DataBuilder;

/// <summary>TCGdex 카드 파일(TypeScript)의 객체 리터럴만 읽는 작은 해석기. 문자열, 숫자, 배열, 객체를 지원합니다.</summary>
public sealed class TsLiteral(string source, int position)
{
    private int _pos = position;

    /// <summary>"const 이름: 형식 = { ... }"에서 객체 부분을 읽습니다.</summary>
    public static Dictionary<string, object?> ParseConst(string source)
    {
        var start = source.IndexOf("= {", StringComparison.Ordinal);
        if (start < 0) throw new InvalidDataException("객체 정의를 찾을 수 없습니다.");
        return (Dictionary<string, object?>)new TsLiteral(source, start + 2).Value()!;
    }

    private object? Value()
    {
        Skip();
        return source[_pos] switch
        {
            '{' => Object(),
            '[' => Array(),
            '"' or '\'' or '`' => Text(),
            _ => Bare(),
        };
    }

    private Dictionary<string, object?> Object()
    {
        var result = new Dictionary<string, object?>();
        for (_pos++; ;)
        {
            Skip();
            if (source[_pos] == '}') { _pos++; return result; }
            var key = source[_pos] is '"' or '\'' ? Text() : Bare();
            Skip();
            if (source[_pos] == ':') { _pos++; result[key] = Value(); }
            Skip();
            if (source[_pos] == ',') _pos++;
        }
    }

    private List<object?> Array()
    {
        var result = new List<object?>();
        for (_pos++; ;)
        {
            Skip();
            if (source[_pos] == ']') { _pos++; return result; }
            result.Add(Value());
            Skip();
            if (source[_pos] == ',') _pos++;
        }
    }

    private string Text()
    {
        var quote = source[_pos++];
        var text = new StringBuilder();
        for (; source[_pos] != quote; _pos++)
        {
            if (source[_pos] != '\\') { text.Append(source[_pos]); continue; }
            _pos++;
            switch (source[_pos])
            {
                case 'n': text.Append('\n'); break;
                case 't': text.Append(' '); break;
                case 'u': text.Append((char)Convert.ToInt32(source.Substring(_pos + 1, 4), 16)); _pos += 4; break;
                default: text.Append(source[_pos]); break;
            }
        }
        _pos++;
        return text.ToString();
    }

    private string Bare()
    {
        var start = _pos;
        while (!",:{}[]".Contains(source[_pos]) && !char.IsWhiteSpace(source[_pos])) _pos++;
        if (_pos == start) throw new InvalidDataException($"읽을 수 없는 문자: {source[_pos]}");
        return source[start.._pos];
    }

    private void Skip()
    {
        while (true)
        {
            if (char.IsWhiteSpace(source[_pos])) _pos++;
            else if (source.AsSpan(_pos).StartsWith("//")) _pos = source.IndexOf('\n', _pos);
            else if (source.AsSpan(_pos).StartsWith("/*")) _pos = source.IndexOf("*/", _pos, StringComparison.Ordinal) + 2;
            else return;
        }
    }
}
