using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace OpenAC.Net.NFSe.Nacional.Common.Model;

/// <summary>Parâmetros de retenção do ISSQN cadastrados pelo município para a competência consultada.</summary>
public sealed class ParametrosRetencaoMunicipal
{
    /// <summary>Retenção legal do art. 6º, § 2º, II da LC 116/2003, quando informada pelo município.</summary>
    [JsonPropertyName("artigoSexto")]
    public RetencaoArtigoSexto? ArtigoSexto { get; set; }

    /// <summary>Regras de retenção próprias do município. Lista vazia quando o município não cadastrou nenhuma.</summary>
    [JsonPropertyName("retencoesMunicipais")]
    public List<RegraRetencaoMunicipal> RetencoesMunicipais { get; set; } = [];
}
