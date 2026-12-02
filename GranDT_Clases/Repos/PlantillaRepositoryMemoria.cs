using System.Collections.Generic;
using System.Linq;
using Dapper;
using Mundial2026_wazaaaaa.Clases_sql; // Tu namespace de conexión
using GranDT_Clases;
using GranDT_Clases.IRepos;
using System.Data;

namespace GranDT_Clases.Repositories
{
    public class PlantillaRepositoryMemoria : IPlantillaRepository
    {
        private readonly Conexion _conexionBD;

        private sealed class PuntuacionDePlantilla
        {
            public int IdPlantilla { get; set; }
            public string IdPuntuacion { get; set; } = string.Empty;
            public int Fecha { get; set; }
            public decimal Puntaje { get; set; }
            public int IdJugador { get; set; }
        }

        public PlantillaRepositoryMemoria()
        {
            _conexionBD = new Conexion();
        }

        public List<Plantilla> ObtenerTodos()
        {
            var db = _conexionBD.establecerconexion();
            
            try
            {
                var plantillas = db.Query<Plantilla>(
                    "sp_ObtenerTodasPlantillas",
                    commandType: CommandType.StoredProcedure
                ).ToList();
                return plantillas;
            }
            finally
            {
                _conexionBD.cerrarConexion();
            }
        }

        public Plantilla? ObtenerPorId(int id)
        {
            var db = _conexionBD.establecerconexion();
            
            try
            {
                return db.QueryFirstOrDefault<Plantilla>(
                    "sp_ObtenerPlantillaPorId",
                    new { p_IdPlantilla = id },
                    commandType: CommandType.StoredProcedure
                );
            }
            finally
            {
                _conexionBD.cerrarConexion();
            }
        }

        public Plantilla? ObtenerCompletaPorId(int id)
        {
            var db = _conexionBD.establecerconexion();

            try
            {
                var plantilla = db.QueryFirstOrDefault<Plantilla>(
                    "sp_ObtenerPlantillaPorId",
                    new { p_IdPlantilla = id },
                    commandType: CommandType.StoredProcedure);

                if (plantilla == null)
                    return null;

                var integrantes = db.Query<PlantillaJugador, Futbolista, Posicion, PlantillaJugador>(
                    """
                    SELECT
                        pj.IdPlantilla, pj.IdJugador, pj.Numero, pj.EsSuplente,
                        j.IdJugador AS JugadorId, j.Nombre, j.Apellido, j.Apodo, j.Precio,
                        j.FechaNacimiento, j.IdEquipo,
                        pos.IdPosicion, pos.Nombre
                    FROM PlantillaJugador pj
                    INNER JOIN Jugador j ON j.IdJugador = pj.IdJugador
                    LEFT JOIN Posicion pos ON pos.IdPosicion = j.IdPosicion
                    WHERE pj.IdPlantilla = @IdPlantilla
                    """,
                    (integrante, jugador, posicion) =>
                    {
                        jugador.IdJugador = integrante.IdJugador;
                        jugador.Posicion = posicion;
                        integrante.Futbolista = jugador;
                        return integrante;
                    },
                    new { IdPlantilla = id },
                    splitOn: "JugadorId,IdPosicion").ToList();

                foreach (var integrante in integrantes)
                {
                    if (integrante.Futbolista == null)
                        continue;

                    if (integrante.EsSuplente)
                        plantilla.Jugadores_sup.Add(integrante.Futbolista);
                    else
                        plantilla.Jugadores.Add(integrante.Futbolista);
                }

                var puntajes = db.Query<Puntuacion>(
                    """
                    SELECT p.IdPuntuacion, p.Fecha, p.Puntaje, p.IdJugador
                    FROM Puntuacion p
                    INNER JOIN PlantillaJugador pj ON pj.IdJugador = p.IdJugador
                    WHERE pj.IdPlantilla = @IdPlantilla
                    """,
                    new { IdPlantilla = id }).ToList();
                var jugadoresPorId = plantilla.Jugadores
                    .Concat(plantilla.Jugadores_sup)
                    .ToDictionary(jugador => jugador.IdJugador);

                foreach (var puntaje in puntajes)
                {
                    if (jugadoresPorId.TryGetValue(puntaje.IdJugador, out var jugador))
                    {
                        jugador.HistorialPuntajes.Add(puntaje);
                    }
                }

                return plantilla;
            }
            finally
            {
                _conexionBD.cerrarConexion();
            }
        }

        public Plantilla Agregar(Plantilla plantilla)
        {
            var db = _conexionBD.establecerconexion();
            
            try
            {
                plantilla.IdPlantilla = db.QuerySingle<int>(
                    "sp_AgregarPlantilla",
                    new 
                    { 
                        p_Presupuesto = plantilla.Presupuesto
                    },
                    commandType: CommandType.StoredProcedure
                );

                return plantilla;
            }
            finally
            {
                _conexionBD.cerrarConexion();
            }
        }

        public Plantilla CrearCompleta(Plantilla plantilla, IReadOnlyCollection<PlantillaJugador> integrantes)
        {
            var db = _conexionBD.establecerconexion();
            try
            {
                using var transaccion = db.BeginTransaction();
                plantilla.IdPlantilla = db.QuerySingle<int>(
                    "sp_AgregarPlantilla",
                    new { p_Presupuesto = plantilla.Presupuesto },
                    transaccion,
                    commandType: CommandType.StoredProcedure);

                foreach (var integrante in integrantes)
                {
                    integrante.IdPlantilla = plantilla.IdPlantilla;
                    db.Execute(
                        "sp_AgregarPlantillaJugador",
                        new
                        {
                            p_IdPlantilla = plantilla.IdPlantilla,
                            p_IdJugador = integrante.IdJugador,
                            p_Numero = integrante.Numero,
                            p_EsSuplente = integrante.EsSuplente
                        },
                        transaccion,
                        commandType: CommandType.StoredProcedure);
                }

                var titulares = db.QuerySingle<int>(
                    """
                    SELECT COUNT(*)
                    FROM PlantillaJugador
                    WHERE IdPlantilla = @IdPlantilla AND EsSuplente = 0
                    """,
                    new { plantilla.IdPlantilla },
                    transaccion);

                if (titulares == 11)
                {
                    db.Execute(
                        "sp_ValidarPlantilla",
                        new { p_IdPlantilla = plantilla.IdPlantilla },
                        transaccion,
                        commandType: CommandType.StoredProcedure);
                }

                transaccion.Commit();
                return plantilla;
            }
            finally
            {
                _conexionBD.cerrarConexion();
            }
        }

        public Plantilla CrearCompleta(string email, Plantilla plantilla, IReadOnlyCollection<PlantillaJugador> integrantes)
        {
            var db = _conexionBD.establecerconexion();

            try
            {
                using var transaccion = db.BeginTransaction();
                plantilla.IdPlantilla = db.QuerySingle<int>(
                    "sp_AgregarPlantillaParaUsuario",
                    new { p_Presupuesto = plantilla.Presupuesto, p_Email = email },
                    transaccion,
                    commandType: CommandType.StoredProcedure);

                foreach (var integrante in integrantes)
                {
                    integrante.IdPlantilla = plantilla.IdPlantilla;
                    db.Execute(
                        "sp_AgregarPlantillaJugador",
                        new
                        {
                            p_IdPlantilla = plantilla.IdPlantilla,
                            p_IdJugador = integrante.IdJugador,
                            p_Numero = integrante.Numero,
                            p_EsSuplente = integrante.EsSuplente
                        },
                        transaccion,
                        commandType: CommandType.StoredProcedure);
                }

                var cantidadTitulares = db.QuerySingle<int>(
                    """
                    SELECT COUNT(*)
                    FROM PlantillaJugador
                    WHERE IdPlantilla = @IdPlantilla AND EsSuplente = 0
                    """,
                    new { plantilla.IdPlantilla },
                    transaccion);

                if (cantidadTitulares == 11)
                {
                    db.Execute(
                        "sp_ValidarPlantilla",
                        new { p_IdPlantilla = plantilla.IdPlantilla },
                        transaccion,
                        commandType: CommandType.StoredProcedure);
                }

                transaccion.Commit();
                return plantilla;
            }
            finally
            {
                _conexionBD.cerrarConexion();
            }
        }

        public List<Plantilla> ObtenerTodasDeUsuario(string email)
        {
            var db = _conexionBD.establecerconexion();

            try
            {
                using var resultados = db.QueryMultiple(
                    "sp_ObtenerPlantillaPorUsuario",
                    new { p_Email = email },
                    commandType: CommandType.StoredProcedure);

                var plantillas = resultados.Read<Plantilla>().ToList();
                var plantillasPorId = plantillas.ToDictionary(plantilla => plantilla.IdPlantilla);

                var miembros = resultados.Read<PlantillaJugador, Futbolista, Posicion, PlantillaJugador>(
                    (miembro, jugador, posicion) =>
                    {
                        miembro.IdJugador = jugador.IdJugador;
                        jugador.Posicion = posicion;
                        miembro.Futbolista = jugador;
                        return miembro;
                    },
                    splitOn: "IdJugador,IdPosicion").ToList();

                var jugadores = new Dictionary<(int IdPlantilla, int IdJugador), Futbolista>();

                foreach (var miembro in miembros)
                {
                    if (miembro.Futbolista == null
                        || !plantillasPorId.TryGetValue(miembro.IdPlantilla, out var plantilla))
                    {
                        continue;
                    }

                    jugadores.Add((miembro.IdPlantilla, miembro.IdJugador), miembro.Futbolista);

                    if (miembro.EsSuplente)
                    {
                        plantilla.Jugadores_sup.Add(miembro.Futbolista);
                    }
                    else
                    {
                        plantilla.Jugadores.Add(miembro.Futbolista);
                    }
                }

                var puntuaciones = resultados.Read<PuntuacionDePlantilla>();
                foreach (var puntuacion in puntuaciones)
                {
                    if (jugadores.TryGetValue((puntuacion.IdPlantilla, puntuacion.IdJugador), out var jugador))
                    {
                        jugador.HistorialPuntajes.Add(new Puntuacion
                        {
                            IdPuntuacion = puntuacion.IdPuntuacion,
                            Fecha = puntuacion.Fecha,
                            Puntaje = puntuacion.Puntaje,
                            IdJugador = puntuacion.IdJugador
                        });
                    }
                }

                return plantillas;
            }
            finally
            {
                _conexionBD.cerrarConexion();
            }
        }

        public bool Eliminar(int id)
        {
            var db = _conexionBD.establecerconexion();
            
            try
            {
                int filasAfectadas = db.Execute(
                    "sp_EliminarPlantilla",
                    new { p_IdPlantilla = id },
                    commandType: CommandType.StoredProcedure
                );

                return filasAfectadas > 0;
            }
            finally
            {
                _conexionBD.cerrarConexion();
            }
        }
    }
}