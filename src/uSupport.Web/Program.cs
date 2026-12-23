WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder.CreateUmbracoBuilder()
	.AddBackOffice()
	.AddWebsite()
	.AddComposers()
	.Build();

WebApplication app = builder.Build();

// Development emails are written to this folder, and Umbraco doesn't create it
if (app.Configuration["Umbraco:CMS:Global:Smtp:PickupDirectoryLocation"] is { Length: > 0 } mailFolder)
	Directory.CreateDirectory(mailFolder);

await app.BootUmbracoAsync();

app.UseHttpsRedirection();

app.UseUmbraco()
	.WithMiddleware(u =>
	{
		u.UseBackOffice();
		u.UseWebsite();
	})
	.WithEndpoints(u =>
	{
		u.UseBackOfficeEndpoints();
		u.UseWebsiteEndpoints();
	});

await app.RunAsync();