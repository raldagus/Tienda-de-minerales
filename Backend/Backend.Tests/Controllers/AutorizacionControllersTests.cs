using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using TiendaApi.Controllers;
using Xunit;

namespace Backend.Tests.Controllers;

public class AutorizacionControllersTests
{
    public static TheoryData<Type, string> MetodosDeEscritura => new()
    {
        { typeof(ProductosController), nameof(ProductosController.Agregar) },
        { typeof(ProductosController), nameof(ProductosController.Modificar) },
        { typeof(ProductosController), nameof(ProductosController.Eliminar) },
        { typeof(ProductosController), nameof(ProductosController.SubirImagen) },
        { typeof(ProductosController), nameof(ProductosController.EliminarImagen) },
        { typeof(CategoriasController), nameof(CategoriasController.Agregar) },
        { typeof(CategoriasController), nameof(CategoriasController.Modificar) },
        { typeof(CategoriasController), nameof(CategoriasController.Eliminar) },
    };

    public static TheoryData<Type, string> MetodosDeLecturaPublicos => new()
    {
        { typeof(ProductosController), nameof(ProductosController.ObtenerTodos) },
        { typeof(ProductosController), nameof(ProductosController.ObtenerPorId) },
        { typeof(CategoriasController), nameof(CategoriasController.ObtenerTodos) },
        { typeof(CategoriasController), nameof(CategoriasController.ObtenerPorId) },
    };

    [Theory]
    [MemberData(nameof(MetodosDeEscritura))]
    public void Los_endpoints_de_escritura_requieren_autorizacion(Type controller, string metodo)
    {
        var info = controller.GetMethod(metodo, BindingFlags.Public | BindingFlags.Instance)!;

        Assert.NotNull(info.GetCustomAttribute<AuthorizeAttribute>());
        Assert.Null(info.GetCustomAttribute<AllowAnonymousAttribute>());
    }

    [Theory]
    [MemberData(nameof(MetodosDeLecturaPublicos))]
    public void Los_endpoints_de_lectura_del_catalogo_siguen_siendo_publicos(Type controller, string metodo)
    {
        var info = controller.GetMethod(metodo, BindingFlags.Public | BindingFlags.Instance)!;

        Assert.Null(info.GetCustomAttribute<AuthorizeAttribute>());
        Assert.Null(controller.GetCustomAttribute<AuthorizeAttribute>());
    }
}
