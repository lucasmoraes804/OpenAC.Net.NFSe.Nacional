using System.Text.Json;
using System.Text.Json.Serialization;
using OpenAC.Net.NFSe.Nacional.Common.Converter;

namespace OpenAC.Net.NFSe.Nacional.Common.Model;

/// <summary>Resultado da consulta dos parâmetros de retenção do ISSQN do município.</summary>
/// <remarks>
/// Quando o município não tem parâmetros de retenção para a competência, o Ambiente Nacional responde
/// HTTP 404 com <see cref="Retencoes"/> nulo e o motivo em <see cref="Mensagem"/>.
/// </remarks>
public sealed class RespostaConsultaRetencoesMunicipais : RespostaBase
{
    internal static readonly JsonSerializerOptions OpcoesJson = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new TipoRetencaoISSQNJsonConverter() }
    };

    /// <summary>Parâmetros de retenção do município; <c>null</c> quando não há parâmetros para a competência.</summary>
    [JsonPropertyName("retencoes")]
    public ParametrosRetencaoMunicipal? Retencoes { get; set; }

    /// <summary>Mensagem retornada pelo Ambiente Nacional.</summary>
    [JsonPropertyName("mensagem")]
    public string? Mensagem { get; set; }
}
