using KidoDonghaeng.Shared;
using KidoDonghaeng.Shared.Services;
using KidoDonghaeng.Web.Services;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<Routes>("#app");

builder.Services.AddKidoShared();
builder.Services.AddScoped<IDataStorage, LocalStorageDataStorage>();
builder.Services.AddScoped<INotificationService>(_ => new UnsupportedNotificationService(
    "웹 미리보기에서는 알림이 울리지 않습니다. 설정 화면만 확인할 수 있어요."));

await builder.Build().RunAsync();
