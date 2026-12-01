using GranDT_Clases;
using GranDT_Clases.IRepos;
using GranDT_Clases.Servicios;

namespace GranDT_Clases.Services;

public class PlantillaService
{
    private const decimal PresupuestoMaximoPermitido = 9999999999999999.99m;
    private const int CantidadMaximaPermitida = 20;
    private static readonly (string Posicion, int Maximo)[] LimitesPorPosicion =
    {
        ("Arquero", 1),
        ("Defensor", 4),
        ("Mediocampista", 4),
        ("Delantero", 2)
    };

    private readonly IPlantillaRepository repository;
    private readonly IJugadorRepository? jugadorRepository;
    private readonly UsuarioService? usuarioService;

    public PlantillaService(
        IPlantillaRepository repository,
        IJugadorRepository? jugadorRepository = null,
        UsuarioService? usuarioService = null)
    {
        this.repository = repository;
        this.jugadorRepository = jugadorRepository;
        this.usuarioService = usuarioService;
    }

    public List<Plantilla> ObtenerTodos()
    {
        return repository.ObtenerTodos();
    }

    public Plantilla? ObtenerPorId(int id)
    {
        return repository.ObtenerPorId(id);
    }

    public Plantilla? ObtenerCompletaPorId(int id)
    {
        return repository.ObtenerCompletaPorId(id);
    }

    public Plantilla? ObtenerPorUsuario(string email)
    {
        return repository.ObtenerPorUsuario(email);
    }

    public Plantilla Agregar(Plantilla plantilla)
    {
        return repository.Agregar(plantilla);
    }

    public decimal ObtenerGasto(Plantilla plantilla)
    {
        return plantilla.Jugadores
            .Concat(plantilla.Jugadores_sup)
            .Sum(jugador => jugador.Precio);
    }

    public decimal ObtenerPresupuestoDisponible(Plantilla plantilla)
    {
        return plantilla.Presupuesto - ObtenerGasto(plantilla);
    }

    public void ValidarAgregarJugador(Plantilla plantilla, Futbolista futbolista, bool esSuplente)
    {
        if (plantilla.Jugadores.Count + plantilla.Jugadores_sup.Count >= plantilla.CantidadMaximaJugadores)
            throw new ArgumentException($"La plantilla no puede superar {plantilla.CantidadMaximaJugadores} jugadores.");

        if (ObtenerGasto(plantilla) + futbolista.Precio > plantilla.Presupuesto)
            throw new ArgumentException("El costo total supera el presupuesto disponible.");

        if (esSuplente)
            return;

        var limite = LimitesPorPosicion.FirstOrDefault(item => item.Posicion == futbolista.Posicion?.Nombre);
        if (limite.Posicion == null)
            throw new ArgumentException("El futbolista debe tener una posición válida.");

        if (plantilla.Jugadores.Count(jugador => jugador.Posicion?.Nombre == limite.Posicion) >= limite.Maximo)
            throw new ArgumentException($"La plantilla ya alcanzó el máximo de {limite.Maximo} {limite.Posicion.ToLower()} titulares.");
    }

    public Plantilla CrearCompleta(
        decimal presupuesto,
        IReadOnlyCollection<PlantillaJugador> integrantes)
    {
        if (jugadorRepository == null)
        {
            throw new InvalidOperationException("Server Internal Error");
        }

        if (presupuesto <= 0 || presupuesto > PresupuestoMaximoPermitido)
        {
            throw new ArgumentOutOfRangeException(
                nameof(presupuesto),
                $"El presupuesto debe ser mayor que 0 y no superar {PresupuestoMaximoPermitido}.");
        }

        if (integrantes.Select(integrante => integrante.IdJugador).Distinct().Count() != integrantes.Count)
        {
            throw new ArgumentException("No se puede agregar dos veces al mismo jugador.", nameof(integrantes));
        }

        var plantilla = new Plantilla
        {
            Presupuesto = presupuesto,
            CantidadMaximaJugadores = CantidadMaximaPermitida
        };

        foreach (var integrante in integrantes)
        {
            var futbolista = jugadorRepository.ObtenerPorId(integrante.IdJugador)
                ?? throw new KeyNotFoundException($"No existe el jugador {integrante.IdJugador}.");

            integrante.Futbolista = futbolista;

            if (integrante.EsSuplente)
            {
                plantilla.Jugadores_sup.Add(futbolista);
            }
            else
            {
                plantilla.Jugadores.Add(futbolista);
            }
        }

        ValidarPlantilla(plantilla, integrantes.Count);

        return repository.CrearCompleta(plantilla, integrantes);
    }

    public Plantilla CrearCompleta(
        decimal presupuesto,
        IReadOnlyCollection<int> titulares,
        IReadOnlyCollection<int> suplentes)
    {
        var integrantes = CrearIntegrantes(titulares, suplentes);
        return CrearCompleta(presupuesto, integrantes);
    }

    public Plantilla CrearCompleta(
        string email,
        decimal presupuesto,
        IReadOnlyCollection<PlantillaJugador> integrantes)
    {
        if (jugadorRepository == null)
        {
            throw new InvalidOperationException("No está configurada la validación de la plantilla.");
        }

        if (presupuesto <= 0 || presupuesto > PresupuestoMaximoPermitido)
        {
            throw new ArgumentOutOfRangeException(
                nameof(presupuesto),
                $"El presupuesto debe ser mayor que 0 y no superar {PresupuestoMaximoPermitido}.");
        }

        if (integrantes.Select(integrante => integrante.IdJugador).Distinct().Count() != integrantes.Count)
        {
            throw new ArgumentException("No se puede agregar dos veces al mismo jugador.", nameof(integrantes));
        }

        var plantilla = new Plantilla
        {
            Presupuesto = presupuesto,
            CantidadMaximaJugadores = CantidadMaximaPermitida
        };

        foreach (var integrante in integrantes)
        {
            var futbolista = jugadorRepository.ObtenerPorId(integrante.IdJugador)
                ?? throw new KeyNotFoundException($"No existe el jugador {integrante.IdJugador}.");

            integrante.Futbolista = futbolista;
            if (integrante.EsSuplente)
                plantilla.Jugadores_sup.Add(futbolista);
            else
                plantilla.Jugadores.Add(futbolista);
        }

        ValidarPlantilla(plantilla, integrantes.Count);
        return repository.CrearCompleta(email, plantilla, integrantes);
    }

    public Plantilla? CrearCompletaParaUsuario(
    string email,
    decimal presupuesto,
    IReadOnlyCollection<int> titulares,
    IReadOnlyCollection<int> suplentes)
{
    if (usuarioService == null)
        throw new InvalidOperationException("No está configurada la validación del usuario.");

    if (string.IsNullOrWhiteSpace(email))
        throw new ArgumentException("El email es obligatorio.", nameof(email));

    email = email.Trim();

    // Único punto que produce el 404: el usuario no existe
    if (usuarioService.ObtenerPor(email) == null)
        return null;

    var nuevaPlantilla = CrearCompleta(email, presupuesto, CrearIntegrantes(titulares, suplentes));
    return ObtenerCompletaPorId(nuevaPlantilla.IdPlantilla) ?? nuevaPlantilla;
}

public List<Plantilla>? ObtenerTodasDeUsuario(string email)
{
    if (usuarioService == null)
        throw new InvalidOperationException("No está configurada la validación del usuario.");

    if (string.IsNullOrWhiteSpace(email))
        throw new ArgumentException("El email es obligatorio.", nameof(email));

    email = email.Trim();

    if (usuarioService.ObtenerPor(email) == null)
        return null;

    var plantilla = ObtenerPorUsuario(email);
    return plantilla == null ? new List<Plantilla>() : new List<Plantilla> { plantilla };
}

    public decimal PuntajeFecha(Plantilla plantilla, int fecha)
    {
        ValidarFecha(fecha);

        return plantilla.Jugadores
            .SelectMany(jugador => jugador.HistorialPuntajes)
            .Where(puntuacion => puntuacion.Fecha == fecha)
            .Sum(puntuacion => puntuacion.Puntaje);
    }

    public decimal? ObtenerPuntajeFecha(int idPlantilla, int fecha)
    {
        ValidarFecha(fecha);

        var plantilla = repository.ObtenerCompletaPorId(idPlantilla);
        return plantilla == null ? null : PuntajeFecha(plantilla, fecha);
    }

    public List<string>? ObtenerErroresValidacion(int idPlantilla)
    {
        var plantilla = repository.ObtenerCompletaPorId(idPlantilla);
        return plantilla == null ? null : ObtenerErroresValidacion(plantilla, exigirFormacionCompleta: true);
    }

    private void ValidarPlantilla(Plantilla plantilla, int cantidadIntegrantes)
    {
        var errores = ObtenerErroresValidacion(plantilla, cantidadIntegrantes, exigirFormacionCompleta: false);
        if (errores.Count > 0)
        {
            throw new ArgumentException($"La plantilla no es válida: {string.Join("; ", errores)}.", nameof(plantilla));
        }
    }

    private List<string> ObtenerErroresValidacion(Plantilla plantilla, bool exigirFormacionCompleta)
    {
        var cantidadIntegrantes = plantilla.Jugadores.Count + plantilla.Jugadores_sup.Count;
        return ObtenerErroresValidacion(plantilla, cantidadIntegrantes, exigirFormacionCompleta);
    }

    private List<string> ObtenerErroresValidacion(
        Plantilla plantilla,
        int cantidadIntegrantes,
        bool exigirFormacionCompleta)
    {
        var gasto = ObtenerGasto(plantilla);
        var errores = new List<string>();
        var integrantes = plantilla.Jugadores.Concat(plantilla.Jugadores_sup).ToList();

        if (gasto > plantilla.Presupuesto)
        {
            errores.Add("el costo total supera el presupuesto disponible");
        }

        if (cantidadIntegrantes > plantilla.CantidadMaximaJugadores)
        {
            errores.Add($"la cantidad supera el máximo de {plantilla.CantidadMaximaJugadores} jugadores");
        }

        if (integrantes.Select(jugador => jugador.IdJugador).Distinct().Count() != integrantes.Count)
        {
            errores.Add("la plantilla contiene futbolistas duplicados");
        }

        if (!TieneFormacionTitularValida(plantilla.Jugadores, exigirFormacionCompleta))
        {
            errores.Add(exigirFormacionCompleta
                ? "la formación titular debe tener exactamente 1 arquero, 4 defensores, 4 mediocampistas y 2 delanteros"
                : "la plantilla no puede superar 1 arquero, 4 defensores, 4 mediocampistas y 2 delanteros titulares");
        }

        return errores;
    }

    private static bool TieneFormacionTitularValida(List<Futbolista> titulares, bool exigirFormacionCompleta)
    {
        return LimitesPorPosicion.All(limite =>
        {
            var cantidad = titulares.Count(jugador => jugador.Posicion?.Nombre == limite.Posicion);
            return exigirFormacionCompleta ? cantidad == limite.Maximo : cantidad <= limite.Maximo;
        });
    }

    private static void ValidarFecha(int fecha)
    {
        if (fecha is < 1 or >= 50)
        {
            throw new ArgumentOutOfRangeException(nameof(fecha), "La fecha debe estar entre 1 y 49.");
        }
    }

    private static List<PlantillaJugador> CrearIntegrantes(
        IReadOnlyCollection<int> titulares,
        IReadOnlyCollection<int> suplentes)
    {
        return titulares
            .Select((idJugador, indice) => new PlantillaJugador
            {
                IdJugador = idJugador,
                Numero = indice + 1,
                EsSuplente = false
            })
            .Concat(suplentes.Select((idJugador, indice) => new PlantillaJugador
            {
                IdJugador = idJugador,
                Numero = titulares.Count + indice + 1,
                EsSuplente = true
            }))
            .ToList();
    }

    public bool Eliminar(int id)
    {
        return repository.Eliminar(id);
    }
}