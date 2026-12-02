namespace GranDT_api.Contracts.Requests;

public sealed class CrearEquipoRequest
{
    public int IdEquipo { get; set; }
    public string Nombre { get; set; } = string.Empty;
}
