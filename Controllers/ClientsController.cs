using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.Sqlite;
using ClientContactManager.Data;
using ClientContactManager.Models;

namespace ClientContactManager.Controllers
{
    public class ClientsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ClientsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: Clients
        public async Task<IActionResult> Index()
        {
            var clients = await _context.Clients
                .Include(c => c.ClientContacts)
                .OrderBy(c => c.Name)
                .ToListAsync();

            return View(clients);
        }

        // GET: Clients/Create
        [HttpGet]
        public IActionResult Create()
        {
            return View(new Client());
        }

        // Generate the alphabetic part of the client code
        private static string GeneratePrefix(string clientName)
        {
            string[] words = clientName
                .Trim()
                .ToUpperInvariant()
                .Split(
                    ' ',
                    StringSplitOptions.RemoveEmptyEntries
                );

            string prefix;

            if (words.Length > 1)
            {
                prefix = new string(
                    words
                        .Select(w => w.FirstOrDefault(
                            c => c >= 'A' && c <= 'Z'))
                        .Where(c => c >= 'A' && c <= 'Z')
                        .Take(3)
                        .ToArray()
                );
            }
            else
            {
                prefix = new string(
                    clientName
                        .ToUpperInvariant()
                        .Where(c => c >= 'A' && c <= 'Z')
                        .Take(3)
                        .ToArray()
                );
            }

            char nextLetter = 'A';

            while (prefix.Length < 3)
            {
                prefix += nextLetter;
                nextLetter++;
            }

            return prefix;
        }

        // Find the next unique code
        private async Task<string?> GenerateClientCode(
            string clientName)
        {
            string prefix = GeneratePrefix(clientName);

            var existingCodes = await _context.Clients
                .Where(c => c.ClientCode.StartsWith(prefix))
                .Select(c => c.ClientCode)
                .ToListAsync();

            var usedCodes = existingCodes.ToHashSet();

            for (int number = 1; number <= 999; number++)
            {
                string candidate =
                    prefix + number.ToString("D3");

                if (!usedCodes.Contains(candidate))
                {
                    return candidate;
                }
            }

            return null;
        }

        // POST: Clients/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            [Bind("Name")] Client client)
        {
            client.Name = client.Name?.Trim() ?? "";

            if (string.IsNullOrWhiteSpace(client.Name))
            {
                ModelState.AddModelError(
                    "Name",
                    "Client name is required."
                );
            }

            if (!ModelState.IsValid)
            {
                return View(client);
            }

            // Retry if another request used the same code
            for (int attempt = 0; attempt < 5; attempt++)
            {
                string? generatedCode =
                    await GenerateClientCode(client.Name);

                if (generatedCode == null)
                {
                    ModelState.AddModelError(
                        "",
                        "No available client codes."
                    );

                    return View(client);
                }

                client.ClientCode = generatedCode;

                _context.Clients.Add(client);

                try
                {
                    await _context.SaveChangesAsync();

                    TempData["SuccessMessage"] =
                        "Client created successfully!";

                    return RedirectToAction(nameof(Edit),
                        new { id = client.Id });
                }
                catch (DbUpdateException ex)
                    when (ex.InnerException is SqliteException
                        sqlite && sqlite.SqliteErrorCode == 19)
                {
                    _context.Entry(client).State =
                        EntityState.Detached;
                }
            }

            ModelState.AddModelError(
                "",
                "Could not allocate a unique client code. Try again."
            );

            return View(client);
        }

        // GET: Clients/Edit/5
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var client = await _context.Clients
                .FindAsync(id);

            if (client == null)
            {
                return NotFound();
            }

            return View(client);
        }

        // POST: Clients/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            [Bind("Name")] Client updatedClient)
        {
            var client = await _context.Clients
                .FindAsync(id);

            if (client == null)
            {
                return NotFound();
            }

            updatedClient.Name =
                updatedClient.Name?.Trim() ?? "";

            if (string.IsNullOrWhiteSpace(updatedClient.Name))
            {
                ModelState.AddModelError(
                    "Name",
                    "Client name is required."
                );
            }

            if (!ModelState.IsValid)
            {
                client.Name = updatedClient.Name;
                return View(client);
            }

            // Only update name
            client.Name = updatedClient.Name;

            // ClientCode remains unchanged
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Client updated successfully!";

            return RedirectToAction(nameof(Edit),
                new { id = client.Id });
        }

        // GET: Clients/Links/5
        [HttpGet]
        public async Task<IActionResult> Links(int id)
        {
            var client = await _context.Clients
                .Include(c => c.ClientContacts)
                .ThenInclude(cc => cc.Contact)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (client == null)
            {
                return NotFound();
            }

            var linkedIds = client.ClientContacts
                .Select(cc => cc.ContactId)
                .ToList();

            ViewBag.AvailableContacts =
                await _context.Contacts
                    .Where(c => !linkedIds.Contains(c.Id))
                    .OrderBy(c => c.Surname)
                    .ThenBy(c => c.Name)
                    .ToListAsync();

            return View(client);
        }

        // POST: Clients/LinkContact
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> LinkContact(
            int clientId,
            int contactId)
        {
            bool clientExists = await _context.Clients
                .AnyAsync(c => c.Id == clientId);

            bool contactExists = await _context.Contacts
                .AnyAsync(c => c.Id == contactId);

            if (!clientExists || !contactExists)
            {
                return NotFound();
            }

            bool alreadyLinked =
                await _context.ClientContacts
                    .AnyAsync(cc =>
                        cc.ClientId == clientId &&
                        cc.ContactId == contactId);

            if (!alreadyLinked)
            {
                _context.ClientContacts.Add(
                    new ClientContact
                    {
                        ClientId = clientId,
                        ContactId = contactId
                    });

                try
                {
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateException ex)
                    when (ex.InnerException is SqliteException
                        sqlite && sqlite.SqliteErrorCode == 19)
                {
                    // Another request may have created this link.
                    bool nowLinked = await _context.ClientContacts
                        .AsNoTracking()
                        .AnyAsync(cc =>
                            cc.ClientId == clientId &&
                            cc.ContactId == contactId);

                    if (!nowLinked)
                        throw;
                }
            }

            return RedirectToAction(nameof(Links),
                new { id = clientId });
        }

        // POST: Clients/UnlinkContact
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UnlinkContact(
            int clientId,
            int contactId)
        {
            var link = await _context.ClientContacts
                .FirstOrDefaultAsync(cc =>
                    cc.ClientId == clientId &&
                    cc.ContactId == contactId);

            if (link != null)
            {
                _context.ClientContacts.Remove(link);
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Links),
                new { id = clientId });
        }
    }
}