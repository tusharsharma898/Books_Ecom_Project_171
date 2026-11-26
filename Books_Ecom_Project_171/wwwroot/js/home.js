$(document).ready(function () {

    if ($.fn.DataTable.isDataTable('#productTable')) {
        $('#productTable').DataTable().destroy();
    }

    $('#productTable').DataTable({
        pageLength: 8,
        lengthChange: false,
        searching: true,
        ordering: true,
        paging: true,
        info: true,
        autoWidth: false,
        order: [],
        dom: 'ftip',

        columnDefs: [
            { targets: [0, 6], orderable: false },
            { targets: [0, 6], searchable: false }
        ],

        language: {
            search: '',
            searchPlaceholder: 'Search by title or author...',
            info: 'Showing _START_–_END_ of _TOTAL_ books',
            infoEmpty: 'No books to show',
            infoFiltered: '(filtered from _MAX_)',
            emptyTable: 'No books available yet.',
            zeroRecords: 'No books match your search. Try another title or author.',
            paginate: { previous: '←', next: '→' }
        },

        // Put the search box in the toolbar
        initComplete: function () {
            $('#productTable_filter').appendTo('#bookSearchContainer');
        }
    });

});