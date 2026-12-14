# PostalCode

*LocationInstance control and customization.*

## Commands

### register-location

Register a new LocationInstance.

    register-location --prefab=<string> --position=<x,y,z> --generated=<bool>
    register-location --p=<string> --pos=<x,y,z> --g=<bool>

### deregister-location

Deregister an existing LocationInstance.

    deregister-location --position=<x,y,z>
    deregister-location --pos=<x,y,z>

### list-location

List all LocationInstances for specified prefab *or* fetch the LocationInstance at the specified position or sector.

    list-location --prefab=<string>
    list-location --p=<string>

    list-location --position=<x,y,z>
    list-location --pos=<x,y,z>

    list-location --sector=<x,y>
    list-location --s=<x,y>
