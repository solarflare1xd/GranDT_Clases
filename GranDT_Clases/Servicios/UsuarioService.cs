using System.Collections.Generic;
using GranDT_Clases;
using GranDT_Clases.IRepos;
using Org.BouncyCastle.Crypto.Generators;

namespace GranDT_Clases.Servicios ;

public class UsuarioService
{
    private readonly IUsuarioRepository repository;

    public 
    UsuarioService(IUsuarioRepository repository)
    {
        this.repository = repository;
    }

    public List<Usuario> ObtenerTodos()
    {
        return repository.ObtenerTodos();
    }

    public Usuario? ObtenerPor(string email)
    {
        return repository.ObtenerPorEmail(email);
    }
    public bool datosval(string email, string password)
    {
        
        if (password.Length < 8)
        {
            return false;
        }
        if (!email.Contains("@"))
        {
            return false;
        }

        return true;
        
    }
    public Usuario Agregar(Usuario usuario)
    {
        usuario.Nombre = usuario.Nombre.Trim();
        usuario.Apellido = usuario.Apellido.Trim();
        usuario.Email = usuario.Email.Trim();

        if (usuario.Nacimiento == default || usuario.Nacimiento > DateOnly.FromDateTime(DateTime.UtcNow))
        {
            throw new ArgumentException("La fecha de nacimiento debe ser válida y no futura.", nameof(usuario));
        }

        if (!datosval(usuario.Email, usuario.Password))
        {
            throw new Exception("Datos inválidos");
        }

        if (repository.ObtenerPorEmail(usuario.Email) != null)
        {
            throw new Exception("El usuario ya existe");
        }

        usuario.Password = BCrypt.Net.BCrypt.HashPassword(usuario.Password);
        return repository.Agregar(usuario);
    }

    public Usuario Agregar(
        string nombre,
        string apellido,
        string email,
        DateOnly nacimiento,
        string password)
    {
        return Agregar(new Usuario
        {
            Nombre = nombre,
            Apellido = apellido,
            Email = email,
            Nacimiento = nacimiento,
            Password = password
        });
    }

    public bool Eliminar(string email)
    {
        return repository.Eliminar(email);
    }
    
}