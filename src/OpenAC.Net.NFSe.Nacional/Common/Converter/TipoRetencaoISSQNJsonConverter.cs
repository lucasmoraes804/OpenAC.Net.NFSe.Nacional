using System;
using System.Text.Json;
using System.Text.Json.Serialization;
using OpenAC.Net.NFSe.Nacional.Common.Types;

namespace OpenAC.Net.NFSe.Nacional.Common.Converter;

/// <summary>
/// Conversor JSON para o enum <see cref="TipoRetencaoISSQN"/> a partir do código usado no leiaute
/// (1 - Não Retido; 2 - Retido pelo Tomador; 3 - Retido pelo Intermediário).
/// </summary>
/// <remarks>
/// O enum começa em zero, então a conversão numérica padrão leria o código 2 como
/// <see cref="TipoRetencaoISSQN.RetidoIntermediario"/>.
/// </remarks>
public sealed class TipoRetencaoISSQNJsonConverter : JsonConverter<TipoRetencaoISSQN>
{
    /// <summary>
    /// Lê o código numérico do leiaute e converte para <see cref="TipoRetencaoISSQN"/>.
    /// </summary>
    /// <param name="reader">Leitor JSON.</param>
    /// <param name="typeToConvert">Tipo a ser convertido.</param>
    /// <param name="options">Opções de serialização.</param>
    /// <returns>Valor convertido para <see cref="TipoRetencaoISSQN"/>.</returns>
    /// <exception cref="JsonException">Quando o código não é 1, 2 ou 3.</exception>
    public override TipoRetencaoISSQN Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        var codigo = reader.GetInt32();
        return codigo switch
        {
            1 => TipoRetencaoISSQN.NaoRetido,
            2 => TipoRetencaoISSQN.RetidoTomador,
            3 => TipoRetencaoISSQN.RetidoIntermediario,
            _ => throw new JsonException($"Tipo de retenção do ISSQN desconhecido: {codigo}.")
        };
    }

    /// <summary>
    /// Escreve o valor de <see cref="TipoRetencaoISSQN"/> com o código numérico do leiaute.
    /// </summary>
    /// <param name="writer">Gravador JSON.</param>
    /// <param name="value">Valor a ser escrito.</param>
    /// <param name="options">Opções de serialização.</param>
    public override void Write(Utf8JsonWriter writer, TipoRetencaoISSQN value, JsonSerializerOptions options)
    {
        writer.WriteNumberValue(value switch
        {
            TipoRetencaoISSQN.NaoRetido => 1,
            TipoRetencaoISSQN.RetidoTomador => 2,
            TipoRetencaoISSQN.RetidoIntermediario => 3,
            _ => throw new JsonException($"Tipo de retenção do ISSQN desconhecido: {value}.")
        });
    }
}
