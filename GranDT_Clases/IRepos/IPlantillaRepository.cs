namespace GranDT_Clases.IRepos;

public interface IPlantillaRepository
{
    List<Plantilla> ObtenerTodos();
    Plantilla? ObtenerPorId(int idPlantilla);
    Plantilla? ObtenerCompletaPorId(int idPlantilla) => ObtenerPorId(idPlantilla);
    Plantilla Agregar(Plantilla plantilla);
    bool Eliminar(int idPlantilla);
    List<Plantilla> ObtenerTodasDeUsuario(string email);
    Plantilla CrearCompleta(Plantilla plantilla, IReadOnlyCollection<PlantillaJugador> integrantes)
    {
        throw new NotSupportedException("El repositorio no permite crear plantillas completas.");
    }
    Plantilla CrearCompleta(string email, Plantilla plantilla, IReadOnlyCollection<PlantillaJugador> integrantes) =>
        throw new NotSupportedException("El repositorio no permite asociar una plantilla al usuario.");
}