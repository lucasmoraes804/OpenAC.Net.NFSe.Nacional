using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;

namespace OpenAC.Net.NFSe.Nacional.Common.Model;

/// <summary>Serviço abrangido por uma regra de retenção do ISSQN do município.</summary>
public sealed class ServicoRetencaoMunicipal
{
    /// <summary>
    /// Código completo do serviço no formato do Sistema Nacional, como <c>01.01.01.000</c>:
    /// código de tributação nacional seguido do desdobramento municipal.
    /// </summary>
    [JsonPropertyName("codigoCompleto")]
    public string CodigoCompleto { get; set; } = string.Empty;

    /// <summary>Períodos de vigência do serviço na regra.</summary>
    [JsonPropertyName("historico")]
    public List<VigenciaParametroMunicipal> Historico { get; set; } = [];

    /// <summary>
    /// Código de tributação nacional (cTribNac, 6 dígitos) extraído de <see cref="CodigoCompleto"/>,
    /// ou vazio quando o código completo não tem dígitos suficientes.
    /// </summary>
    [JsonIgnore]
    public string CodigoTributacaoNacional
    {
        get
        {
            var digitos = new string(CodigoCompleto.Where(char.IsDigit).ToArray());
            return digitos.Length >= 6 ? digitos.Substring(0, 6) : string.Empty;
        }
    }

    /// <summary>Indica se o serviço está vigente na regra na data de competência.</summary>
    /// <param name="competencia">Data de competência da DPS.</param>
    /// <returns><see langword="true"/> quando algum período do histórico está vigente na competência.</returns>
    public bool Vigente(DateTime competencia) => Historico.Any(x => x.Vigente(competencia));
}
