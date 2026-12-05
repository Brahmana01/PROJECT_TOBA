package models

// OptionalID translates the existing API convention (0 = no option) to SQL NULL.
func OptionalID(id uint) *uint {
	if id == 0 {
		return nil
	}
	return &id
}

func IDOrZero(id *uint) uint {
	if id == nil {
		return 0
	}
	return *id
}
