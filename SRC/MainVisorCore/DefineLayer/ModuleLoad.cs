
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Loader;

namespace MainVisorCore.DefineLayer;

public static class ModuleLoader
{
    public static TModule LoadModule<TModule>(string moduleName)
        where TModule : class
    {
        var assemblyPath = Path.Combine(
            AppContext.BaseDirectory,
            "Plugins",
            moduleName,
            $"{moduleName}.dll");

        if (!File.Exists(assemblyPath))
        {
            throw new FileNotFoundException($"Module assembly was not found: {moduleName}", assemblyPath);
        }

        var loadContext = new ModuleLoadContext(assemblyPath);
        var assembly = loadContext.LoadFromAssemblyPath(assemblyPath);
        var moduleType = assembly.GetTypes().SingleOrDefault(
            type => !type.IsAbstract && !type.IsInterface && typeof(TModule).IsAssignableFrom(type));

        if (moduleType is null)
        {
            throw new InvalidOperationException(
                $"Module '{moduleName}' does not implement {typeof(TModule).FullName}.");
        }

        return (TModule)(Activator.CreateInstance(moduleType)
            ?? throw new InvalidOperationException($"Module '{moduleName}' could not be instantiated."));
    }

    private sealed class ModuleLoadContext : AssemblyLoadContext
    {
        private readonly AssemblyDependencyResolver _resolver;
        private readonly string _moduleDirectory;

        public ModuleLoadContext(string mainAssemblyPath)
        {
            _resolver = new AssemblyDependencyResolver(mainAssemblyPath);
            _moduleDirectory = Path.GetDirectoryName(mainAssemblyPath)!;
        }

        protected override Assembly? Load(AssemblyName assemblyName)
        {
            if (assemblyName.Name == typeof(MainVisorCore.RuntimeLayer.IUiModule).Assembly.GetName().Name)
            {
                return null;
            }

            var assemblyPath = _resolver.ResolveAssemblyToPath(assemblyName);
            if (assemblyPath is null && assemblyName.Name is { } name)
            {
                var localPath = Path.Combine(_moduleDirectory, $"{name}.dll");
                if (File.Exists(localPath))
                {
                    assemblyPath = localPath;
                }
            }

            return assemblyPath is null ? null : LoadFromAssemblyPath(assemblyPath);
        }

        protected override IntPtr LoadUnmanagedDll(string unmanagedDllName)
        {
            var libraryPath = _resolver.ResolveUnmanagedDllToPath(unmanagedDllName);
            return libraryPath is null ? IntPtr.Zero : LoadUnmanagedDllFromPath(libraryPath);
        }
    }
}