using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ClientContactManager.Data;
using ClientContactManager.Models;

namespace ClientContactManager.Controllers
{
    public class ContactsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ContactsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: Contacts
        public async Task<IActionResult> Index()
        {
            var contacts = await _context.Contacts
                .Include(c => c.ClientContacts)
                .OrderBy(c => c.Surname)
                .ThenBy(c => c.Name)
                .ToListAsync();

            return View(contacts);
        }

        // GET: Contacts/Create
        [HttpGet]
        public IActionResult Create()
        {
            return View(new Contact());
        }

        // POST: Contacts/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            [Bind("Name,Surname,Email")] Contact contact)
        {
            contact.Name = contact.Name?.Trim() ?? "";
            contact.Surname = contact.Surname?.Trim() ?? "";
            contact.Email = contact.Email?.Trim() ?? "";

            ValidateContact(contact);

            if (!ModelState.IsValid)
            {
                return View(contact);
            }

            _context.Contacts.Add(contact);

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Contact created successfully!";

            return RedirectToAction(nameof(Edit),
                new { id = contact.Id });
        }

        // GET: Contacts/Edit/5
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var contact = await _context.Contacts
                .FindAsync(id);

            if (contact == null)
            {
                return NotFound();
            }

            return View(contact);
        }

        // POST: Contacts/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            [Bind("Name,Surname,Email")] Contact updatedContact)
        {
            var contact = await _context.Contacts
                .FindAsync(id);

            if (contact == null)
            {
                return NotFound();
            }

            updatedContact.Name =
                updatedContact.Name?.Trim() ?? "";

            updatedContact.Surname =
                updatedContact.Surname?.Trim() ?? "";

            updatedContact.Email =
                updatedContact.Email?.Trim() ?? "";

            ValidateContact(updatedContact);

            if (!ModelState.IsValid)
            {
                updatedContact.Id = id;
                return View(updatedContact);
            }

            contact.Name = updatedContact.Name;
            contact.Surname = updatedContact.Surname;
            contact.Email = updatedContact.Email;

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Contact updated successfully!";

            return RedirectToAction(nameof(Edit),
                new { id = contact.Id });
        }

        // Validate contact information
        private void ValidateContact(Contact contact)
        {
            if (string.IsNullOrWhiteSpace(contact.Name))
            {
                ModelState.AddModelError(
                    "Name",
                    "Name is required."
                );
            }

            if (string.IsNullOrWhiteSpace(contact.Surname))
            {
                ModelState.AddModelError(
                    "Surname",
                    "Surname is required."
                );
            }

            if (string.IsNullOrWhiteSpace(contact.Email))
            {
                ModelState.AddModelError(
                    "Email",
                    "Email address is required."
                );
            }
            else if (!new System.ComponentModel.DataAnnotations
                .EmailAddressAttribute().IsValid(contact.Email))
            {
                ModelState.AddModelError(
                    "Email",
                    "Enter a valid email address."
                );
            }
        }

        // GET: Contacts/Links/5
        [HttpGet]
        public async Task<IActionResult> Links(int id)
        {
            var contact = await _context.Contacts
                .Include(c => c.ClientContacts)
                .ThenInclude(cc => cc.Client)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (contact == null)
            {
                return NotFound();
            }

            var linkedIds = contact.ClientContacts
                .Select(cc => cc.ClientId)
                .ToList();

            ViewBag.AvailableClients =
                await _context.Clients
                    .Where(c => !linkedIds.Contains(c.Id))
                    .OrderBy(c => c.Name)
                    .ToListAsync();

            return View(contact);
        }

        // POST: Contacts/LinkClient
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> LinkClient(
            int contactId,
            int clientId)
        {
            bool contactExists = await _context.Contacts
                .AnyAsync(c => c.Id == contactId);

            bool clientExists = await _context.Clients
                .AnyAsync(c => c.Id == clientId);

            if (!contactExists || !clientExists)
            {
                return NotFound();
            }

            bool alreadyLinked =
                await _context.ClientContacts
                    .AnyAsync(cc =>
                        cc.ContactId == contactId &&
                        cc.ClientId == clientId);

            if (!alreadyLinked)
            {
                _context.ClientContacts.Add(
                    new ClientContact
                    {
                        ContactId = contactId,
                        ClientId = clientId
                    });

                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Links),
                new { id = contactId });
        }

        // POST: Contacts/UnlinkClient
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UnlinkClient(
            int contactId,
            int clientId)
        {
            var link = await _context.ClientContacts
                .FirstOrDefaultAsync(cc =>
                    cc.ContactId == contactId &&
                    cc.ClientId == clientId);

            if (link != null)
            {
                _context.ClientContacts.Remove(link);

                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Links),
                new { id = contactId });
        }
    }
}