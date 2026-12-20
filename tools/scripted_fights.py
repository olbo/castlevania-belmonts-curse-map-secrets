"""Guide pin to room-specific encounter controller and terminal state.

Verified against the room's trigger shutdown, gate opening or seal removal.
Several rooms have unrelated state machines, so never pick one by proximity.
"""
FIGHTS = {
    # Clock Tower
    195759: ('c9154ee7-94f1-43ff-b47b-26458ac3c651', 2),
    197009: ('81718905-ff3e-402c-89e6-24e12d5a420f', 2),
    195318: ('c9ef1f4d-0821-4a47-b08a-710a322c3767', 1),
    # Catacombs and Main Hall
    194391: ('f8e2a7c1-0825-40f4-97d6-34e6bc34f413', 1),
    197402: ('7c13dcd7-e777-4409-a85b-1bc660fe9029', 1),
    195198: ('89d6c8ee-5c5f-4e3e-92d8-47f9177ea684', 1),
    # Hall of Mirrors, including the four separate seals in room 40
    197102: ('2e4b2548-1b86-4886-a963-550584d878df', 1),
    197069: ('81973133-c01c-473f-b6bd-ac3e8a48b1fa', 2),
    196906: ('ef2b7cd4-baa4-47bd-8cb4-bec1bd1f98a5', 1),
    196908: ('d537d559-0be1-4644-b59f-8400f8ad0158', 1),
    196909: ('7c993466-5f26-4bd9-984b-9d52a375e45f', 4),
    196911: ('4c024cef-bd65-468b-b4cf-569a4ce555ce', 1),
}
